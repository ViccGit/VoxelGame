using System;
using Godot;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using VoxelGame;

[GlobalClass]
public partial class ChunkLoader : Node
{
    public int LoadRadius   = 16; 
    public int UnloadRadius = 18; 
    public float CheckInterval = 0.5f;
    
    public const int MaxConcurrentTasks = 2; 
    public const int MaxEnqueuePerTick = 20;
    public const int MaxUnloadsPerFrame = 8;
    public const int MaxScanRowsPerFrame = 4;

    private Vector3I lastPlayerChunk = new(int.MinValue, 0, int.MinValue);
    private float timer;

    // Queue system variables
    private Queue<Vector3I> loadQueue = new();
    private HashSet<Vector3I> queuedOrGenerating = new();
    private int activeTasks;
    
    private List<Vector3I> pendingToEnqueue = new();
    
    private Vector3I sortCenter;
    private readonly Comparison<Vector3I> distanceComparison;
    
    // --- Incremental load scan state ---
    private int scanX;
    private bool scanInProgress;
    private Vector3I scanCenter;

    // --- Incremental unload scan state ---
    private List<Vector3I> unloadCandidates = new();
    private int unloadIndex;
    private bool unloadInProgress;
    private Vector3I unloadCenter;

    public ChunkLoader()
    {
        distanceComparison = (a, b) =>
            sortCenter.DistanceSquaredTo(a).CompareTo(sortCenter.DistanceSquaredTo(b));
    }

    public override void _Process(double delta)
    {
        ProcessQueue();
        
        if (scanInProgress)
            ContinueScan();

        if (unloadInProgress)
            ContinueUnload();

        timer += (float)delta;
        if (timer < CheckInterval) return;
        timer = 0f;

        var player = Main.Instance.CurrentWorld.GetLocalPlayer();
        if (player == null) return;

        var playerChunk = Main.Instance.CurrentWorld.ChunkManager.VoxelToChunkPosition(player.BlockPosition());
        if (playerChunk == lastPlayerChunk) return;
        lastPlayerChunk = playerChunk;
    
        UpdateChunks(playerChunk);
    }

    private void UpdateChunks(Vector3I center)
    {
        // Collision promotion is cheap (small fixed radius) — always safe to redo immediately.
        Main.Instance.CurrentWorld.ChunkManager.UpdateCachedPlayerChunk(center);
        Main.Instance.CurrentWorld.ChunkManager.PromoteNearbyCollision(center);

        // Don't restart an in-progress load scan — let it finish against its
        // original center. The next CheckInterval tick will pick up the new
        // position anyway, so nothing is lost, and we avoid starving the scan
        // entirely under fast continuous movement.
        if (!scanInProgress)
        {
            scanCenter = center;
            scanX = -LoadRadius;
            scanInProgress = true;
            pendingToEnqueue.Clear();
        }

        // Same principle for unload — don't restart, just let it finish.
        if (!unloadInProgress)
        {
            unloadCenter = center;
            unloadCandidates.Clear();
            unloadCandidates.AddRange(Main.Instance.CurrentWorld.ChunkManager.GetLoadedChunkPositions());
            unloadIndex = 0;
            unloadInProgress = true;
        }
    }

    private void ContinueScan()
    {
        var numChunks = Main.Instance.CurrentWorld.Terrain.ChunkBounds;
        int loadRadiusSq = LoadRadius * LoadRadius;
        int rowsThisFrame = 0;

        while (scanX <= LoadRadius && rowsThisFrame < MaxScanRowsPerFrame)
        {
            int xx = scanX * scanX;
            if (xx <= loadRadiusSq)
            {
                int gx = scanCenter.X + scanX;
                if (gx >= 0 && gx < numChunks.X)
                {
                    for (int z = -LoadRadius; z <= LoadRadius; z++)
                    {
                        if (xx + z * z > loadRadiusSq) continue;

                        int gz = scanCenter.Z + z;
                        if (gz < 0 || gz >= numChunks.Z) continue;

                        for (int y = -LoadRadius / 4; y <= LoadRadius / 4; y++)
                        {
                            int gy = scanCenter.Y + y;
                            if (gy < 0 || gy >= numChunks.Y) continue;

                            var pos = new Vector3I(gx, gy, gz);
                            if (Main.Instance.CurrentWorld.ChunkManager.IsChunkActive(pos)) continue;
                            if (queuedOrGenerating.Contains(pos)) continue;

                            pendingToEnqueue.Add(pos);
                        }
                    }
                }
            }
            scanX++;
            rowsThisFrame++;
        }

        if (scanX > LoadRadius)
        {
            scanInProgress = false;
            sortCenter = scanCenter;
            pendingToEnqueue.Sort(distanceComparison);

            foreach (var pos in pendingToEnqueue)
            {
                if (queuedOrGenerating.Add(pos))
                    loadQueue.Enqueue(pos);
            }
            pendingToEnqueue.Clear(); 
        }
    }

    private void ContinueUnload()
    {
        var manager = Main.Instance.CurrentWorld.ChunkManager;
        int unloadRadiusSq = UnloadRadius * UnloadRadius;
        int processedThisFrame = 0;

        while (unloadIndex < unloadCandidates.Count && processedThisFrame < MaxUnloadsPerFrame)
        {
            var pos = unloadCandidates[unloadIndex];
            unloadIndex++;
            processedThisFrame++;

            int dx = pos.X - unloadCenter.X;
            int dy = pos.Y - unloadCenter.Y;
            int dz = pos.Z - unloadCenter.Z;

            bool outsideHorizontal = dx * dx + dz * dz > unloadRadiusSq;
            bool outsideVertical   = Mathf.Abs(dy) > UnloadRadius;

            if (outsideHorizontal || outsideVertical)
            {
                manager.QueueRemoval(pos);
                queuedOrGenerating.Remove(pos);
            }
        }

        if (unloadIndex >= unloadCandidates.Count)
        {
            unloadInProgress = false;
        }
    }

    private void ProcessQueue()
    {
        while (activeTasks < MaxConcurrentTasks && loadQueue.Count > 0)
        {
            var pos = loadQueue.Dequeue();
            Interlocked.Increment(ref activeTasks);
            
            Task.Run(() =>
            {
                try
                {
                    Main.Instance.CurrentWorld.ChunkManager.GenerateChunkData(pos);
                }
                finally
                {
                    Interlocked.Decrement(ref activeTasks);
                    CallDeferred(MethodName.RemoveFromTracker, pos);
                }
            });
        }
    }

    private void RemoveFromTracker(Vector3I pos)
    {
        queuedOrGenerating.Remove(pos);
    }
}