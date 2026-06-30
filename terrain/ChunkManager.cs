using Godot;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using VoxelGame.terrain;
using System.Collections.Concurrent;
using System.Threading;
using Environment = System.Environment;

[GlobalClass]
public partial class ChunkManager : Node
{
    public readonly MeshingAlgorithm MeshingAlgorithm = new GreedyMeshing();
    [Export] public TerrainAlgorithm TerrainAlgorithm { get; set; }
    
    public ChunkLoader ChunkLoader { get; set; }
    
    private const int MaxChunkCreationsPerFrame = 2;
    private const int MaxRemeshesPerFrame       = 4;

    private readonly PackedScene _chunkScene =
        GD.Load<PackedScene>("res://terrain/chunk.tscn");

    private readonly ConcurrentDictionary<Vector3I, Chunk> _chunks = new();
    private readonly ConcurrentDictionary<Vector3I, byte> _hiddenBlocks = new();
    
    private readonly HashSet<Vector3I> _dirtyChunkPositions = new();
    private readonly object _remeshLock = new();
    
    private readonly ConcurrentDictionary<Vector3I, byte> _emptyChunks = new();
    
    private readonly Queue<Vector3I> _pendingMesh    = new();
    private HashSet<Vector3I> _pendingRemoval = new();
    private readonly ConcurrentDictionary<Vector3I, ChunkDataContainer> _pendingData = new();
    
    private static readonly SemaphoreSlim _meshingSemaphore = new SemaphoreSlim(Environment.ProcessorCount / 2);

    private int _pendingMeshCount = 0;
    private int _pendingRemovalCount = 0;
    private int _pendingDataCount = 0;
    
    private Vector3I _cachedPlayerChunk;
    private bool _hasCachedPlayerChunk;
    
    public ShaderMaterial Mat { get; set; }
    
    public bool IsFullyLoaded { get; private set; } = false;

    // -------------------------------------------------------------------------
    // Lifecycle
    // -------------------------------------------------------------------------

    public override void _Ready()
    {
        if (TerrainAlgorithm == null)
            GD.PushError("[ChunkManager] No TerrainAlgorithm assigned.");
        
        var shader = GD.Load<Shader>("res://shaders/chunk_coloring.gdshader");
        Mat = new ShaderMaterial() { Shader = shader };
        Mat.SetShaderParameter("texture_array", GameRegistry.Instance.BlockRegistry.TextureArray);
        Mat.SetShaderParameter("chunk_size", (float)ChunkData.SIZE);
    }

    // Called on main thread via _Process after data is ready

    public override void _Process(double delta)
    {
        List<Vector3I> positionsToRemesh = null;

        lock (_remeshLock)
        {
            if (_dirtyChunkPositions.Count > 0)
            {
                positionsToRemesh = new List<Vector3I>(MaxRemeshesPerFrame);
                foreach (var pos in _dirtyChunkPositions)
                {
                    if (positionsToRemesh.Count >= MaxRemeshesPerFrame) break;
                    positionsToRemesh.Add(pos);
                }
                foreach (var pos in positionsToRemesh)
                {
                    _dirtyChunkPositions.Remove(pos);
                }
            }
        }
        
        if (positionsToRemesh != null)
        {
            foreach (var pos in positionsToRemesh)
            {
                TryQueueMeshing(pos);
            }
        }

        HashSet<Vector3I> snapshot = null;

        lock (_pendingRemoval)
        {
            if (_pendingRemoval.Count > 0)
            {
                snapshot = _pendingRemoval; // steal the reference
                _pendingRemoval = new HashSet<Vector3I>(); // replace with fresh set
                Interlocked.Exchange(ref _pendingRemovalCount, 0);
            }
        }

        if (snapshot != null)
        {
            foreach (var pos in snapshot)
                RemoveChunk(pos);
        }
        
        List<Vector3I> positionsToCreate = null;
        lock (_pendingMesh)
        {
            if (_pendingMesh.Count > 0)
            {
                positionsToCreate = new List<Vector3I>(MaxChunkCreationsPerFrame);
                while (positionsToCreate.Count < MaxChunkCreationsPerFrame && _pendingMesh.Count > 0)
                {
                    positionsToCreate.Add(_pendingMesh.Dequeue());
                    Interlocked.Decrement(ref _pendingMeshCount);
                }
            }
        }

        if (positionsToCreate != null)
        {
            foreach (var pos in positionsToCreate)
            {
                ChunkDataContainer container = null;

                if (_pendingData.TryRemove(pos, out container))
                    Interlocked.Decrement(ref _pendingDataCount);

                if (container == null)
                {
                    GD.PrintErr($"[ChunkManager] Missing container for {pos} — dropping");
                    continue;
                }

                var chunk = _chunkScene.Instantiate<Chunk>();
                chunk.Position         = container.Position;
                chunk.MeshingAlgorithm = MeshingAlgorithm;
                chunk.ChunkData        = container.ChunkData;

                _chunks[pos] = chunk;
                AddChild(chunk);

                TryQueueMeshing(pos);
                
                foreach (var offset in _neighborOffsets)
                {
                    var neighborPos = pos + offset;
                    if (_chunks.ContainsKey(neighborPos))
                        TryQueueMeshing(neighborPos);
                }
            }
        }
        
        IsFullyLoaded = _pendingMeshCount == 0 && _pendingRemovalCount == 0 && _pendingDataCount == 0;
    }
    
    private static readonly Vector3I[] _neighborOffsets =
    {
        Vector3I.Right, Vector3I.Left,
        Vector3I.Up,    Vector3I.Down,
        Vector3I.Back,  Vector3I.Forward
    };
    
    public bool IsChunkActive(Vector3I gridPos) =>
        _chunks.ContainsKey(gridPos) ||
        _pendingData.ContainsKey(gridPos) || // also make this Concurrent
        _emptyChunks.ContainsKey(gridPos);

    public IEnumerable<Vector3I> GetLoadedChunkPositions() => _chunks.Keys;

    public void QueueRemoval(Vector3I gridPos)
    {
        lock (_pendingRemoval)
        {
            if (_pendingRemoval.Add(gridPos))
                Interlocked.Increment(ref _pendingRemovalCount);
        }
    }
    
    public bool AreChunksMeshed(IEnumerable<Vector3I> positions)
    {
        foreach (var pos in positions)
        {
            if (_chunks.ContainsKey(pos)) continue;
            if (_emptyChunks.ContainsKey(pos)) continue;
            return false;
        }
        return true;
    }
    
    public void UpdateCachedPlayerChunk(Vector3I playerChunk)
    {
        _cachedPlayerChunk = playerChunk;
        _hasCachedPlayerChunk = true;
    }

    private bool ShouldBuildCollision(Vector3I chunkPos)
    {
        if (!_hasCachedPlayerChunk) return false;
        int dx = chunkPos.X - _cachedPlayerChunk.X;
        int dy = chunkPos.Y - _cachedPlayerChunk.Y;
        int dz = chunkPos.Z - _cachedPlayerChunk.Z;
        return dx * dx + dy * dy + dz * dz <= CollisionRadius * CollisionRadius;
    }

    private const int CollisionRadius = 3;
    
    public void PromoteNearbyCollision(Vector3I playerChunk)
    {
        int radiusSq = CollisionRadius * CollisionRadius;
        for (int x = -CollisionRadius; x <= CollisionRadius; x++)
        {
            int xx = x * x;
            if (xx > radiusSq) continue;
            for (int y = -CollisionRadius; y <= CollisionRadius; y++)
            {
                int xxyy = xx + y * y;
                if (xxyy > radiusSq) continue;
                for (int z = -CollisionRadius; z <= CollisionRadius; z++)
                {
                    if (xxyy + z * z > radiusSq) continue;
                    var pos = playerChunk + new Vector3I(x, y, z);
                    if (!_chunks.TryGetValue(pos, out var chunk)) continue;
                    if (!IsInstanceValid(chunk)) continue;
                    if (!chunk.HasMesh) continue;
                    if (chunk.HasCollision) continue;
                    chunk.BuildCollision();
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // Voxel API
    // -------------------------------------------------------------------------

    public void SetBlockHidden(Vector3I worldPos, bool hidden)
    {
        if (hidden) _hiddenBlocks.TryAdd(worldPos, 0);
        else        _hiddenBlocks.TryRemove(worldPos, out _);

        var gridPos = VoxelToChunkPosition(worldPos);
        
        if (_chunks.TryGetValue(gridPos, out var chunk))
            MarkDirty(chunk);
    }

    public bool IsBlockHidden(Vector3I worldPos) => _hiddenBlocks.ContainsKey(worldPos);
    public void AddVoxel(Vector3I pos, Block block)
    {
        var gridPos = VoxelToChunkPosition(pos);
        var local   = GlobalToLocal(pos);

        if (_chunks.TryGetValue(gridPos, out var chunk))
        {
            chunk.ChunkData.AddVoxel(local.X, local.Y, local.Z, block);
            MarkDirty(chunk);
            NotifyNeighborsIfOnBorder(local, gridPos, ChunkData.SIZE);
        }
        else
        {
            GD.PushWarning($"[ChunkManager] AddVoxel: no chunk at {gridPos}");
        }
    }

    public void RemoveVoxel(Vector3I pos)
    {
        var gridPos = VoxelToChunkPosition(pos);
        var chunk   = GetChunkFromGridPos(gridPos);
        if (chunk == null) return;

        var local = GlobalToLocal(pos);
        chunk.ChunkData.RemoveVoxel(local.X, local.Y, local.Z);
        chunk.ChunkData.SetBreakProgress(local.X, local.Y, local.Z, 0);
        
        if (chunk.ChunkData.IsEmpty())
            RemoveChunk(gridPos);
        else
            MarkDirty(chunk);
        
        NotifyNeighborsIfOnBorder(local, gridPos, ChunkData.SIZE);
    }

    public Block GetVoxel(Vector3I pos)
    {
        var chunk = GetChunkFromGridPos(VoxelToChunkPosition(pos));
        if (chunk == null) return null;
        var local = GlobalToLocal(pos);
        return chunk.ChunkData.GetBlock(local.X, local.Y, local.Z);
    }

    public float GetBreakProgress(Vector3I pos)
    {
        var chunk = GetChunkFromGridPos(VoxelToChunkPosition(pos));
        if (chunk == null) return -1;
        var local = GlobalToLocal(pos);
        return chunk.ChunkData.GetBreakProgress(local.X, local.Y, local.Z);
    }
    
    public void SetBreakProgress(Vector3I pos, float progress)
    {
        var gridPos = VoxelToChunkPosition(pos);
        var local   = GlobalToLocal(pos);

        if (_chunks.TryGetValue(gridPos, out var chunk))
        {
            if (progress >= 1)
            {
                RemoveVoxel(pos);
                return;
            }

            chunk.ChunkData.SetBreakProgress(local.X, local.Y, local.Z, progress);
            MarkDirty(chunk);
        }
        else
        {
            GD.PushWarning($"[ChunkManager] AddVoxel: no chunk at {gridPos}");
        }
    }
    
    private void NotifyNeighborsIfOnBorder(Vector3I localPos, Vector3I gridPos, int chunkSize)
    {
        // Define boundary checks
        foreach (var offset in _neighborOffsets)
        {
            // Calculate if local position is at the face touching that neighbor
            if ((offset.X == 1 && localPos.X == chunkSize - 1) || (offset.X == -1 && localPos.X == 0) ||
                (offset.Y == 1 && localPos.Y == chunkSize - 1) || (offset.Y == -1 && localPos.Y == 0) ||
                (offset.Z == 1 && localPos.Z == chunkSize - 1) || (offset.Z == -1 && localPos.Z == 0))
            {
                MarkChunkDirtyAt(gridPos + offset);
            }
        }
    }

    private void MarkChunkDirtyAt(Vector3I targetGridPos)
    {
        if (_chunks.TryGetValue(targetGridPos, out var neighborChunk))
        {
            MarkDirty(neighborChunk);
        }
    }

    // -------------------------------------------------------------------------
    // Chunk lifecycle
    // -------------------------------------------------------------------------
    
    public void GenerateChunkData(Vector3I gridPos)
    {
        var container = GetOrCreateContainer(gridPos);
        TerrainAlgorithm.GenerateData(container.Position, null, container.ChunkData);

        if (container.ChunkData.IsEmpty())
        {
            _pendingData.TryRemove(gridPos, out _);
            Interlocked.Decrement(ref _pendingDataCount);
            _emptyChunks.TryAdd(gridPos, 0);
            return;
        }
        lock (_pendingMesh)
        {
            _pendingMesh.Enqueue(gridPos);
            Interlocked.Increment(ref _pendingMeshCount);
        }
    }

    public Chunk GetChunkFromVoxelPos(Vector3I voxelPos) =>
        _chunks.GetValueOrDefault(VoxelToChunkPosition(voxelPos));
    public Chunk GetChunkFromGridPos(Vector3I gridPos) =>
        _chunks.GetValueOrDefault(gridPos);

    public void RemoveChunk(Vector3I gridPos)
    {
        if (!_chunks.TryGetValue(gridPos, out var chunk)) return;
        _chunks.TryRemove(gridPos, out _); 
        chunk.QueueFree();
    }

    public void MarkDirty(Chunk chunk)
    {
        if (!IsInstanceValid(chunk)) return;
        var gridPos = (Vector3I)chunk.Position / ChunkData.SIZE;
        lock (_remeshLock)
        {
            _dirtyChunkPositions.Add(gridPos);
        }
    }
    private bool AreNeighborsReady(Vector3I pos)
    {
        if (!_chunks.ContainsKey(pos)) return false;
        foreach (var offset in _neighborOffsets)
        {
            if (!_chunks.ContainsKey(pos + offset)) return false;
        }
        return true;
    }

    private bool TryGetAllNeighbors(Vector3I pos, out ChunkData.ChunkDataSnapshot[] neighborSnapshots)
    {
        var numChunks = Main.Instance.CurrentWorld.Terrain.ChunkBounds;
        neighborSnapshots = new ChunkData.ChunkDataSnapshot[_neighborOffsets.Length];

        for (int i = 0; i < _neighborOffsets.Length; i++)
        {
            var neighborPos = pos + _neighborOffsets[i];

            bool outOfBounds =
                neighborPos.X < 0 || neighborPos.X >= numChunks.X ||
                neighborPos.Y < 0 || neighborPos.Y >= numChunks.Y ||
                neighborPos.Z < 0 || neighborPos.Z >= numChunks.Z;

            if (outOfBounds)
            {
                neighborSnapshots[i] = null;
                continue;
            }

            if (_emptyChunks.ContainsKey(neighborPos))
            {
                neighborSnapshots[i] = null;
                continue;
            }

            if (!_chunks.TryGetValue(neighborPos, out var n) || !IsInstanceValid(n))
            {
                neighborSnapshots = null;
                return false;
            }

            neighborSnapshots[i] = n.ChunkData.CloneForMeshing();
        }

        return true;
    }
    
    private void TryQueueMeshing(Vector3I pos)
    {
        if (!_chunks.TryGetValue(pos, out var chunk) || !IsInstanceValid(chunk)) return;
        if (!TryGetAllNeighbors(pos, out var neighborSnapshots)) return;

        Task.Run(async () =>
        {
            await _meshingSemaphore.WaitAsync();
            try
            {
                var context = new MeshingAlgorithm.MeshingContext
                {
                    CenterChunk = chunk.ChunkData.CloneForMeshing(),
                    EastChunk   = neighborSnapshots[0],
                    WestChunk   = neighborSnapshots[1],
                    UpChunk     = neighborSnapshots[2],
                    DownChunk   = neighborSnapshots[3],
                    SouthChunk  = neighborSnapshots[4],
                    NorthChunk  = neighborSnapshots[5],
                };

                MeshData localMeshData = new MeshData();
                MeshingAlgorithm.GenerateMesh(context, localMeshData, ChunkToVoxelPosition(pos));
                var precalculated = MeshingAlgorithm.ComputeMeshArrays(localMeshData);

                Callable.From(() =>
                {
                    if (IsInstanceValid(chunk)) chunk.ApplyPrecalculatedMesh(precalculated, ShouldBuildCollision(pos));
                }).CallDeferred();
            }
            finally
            {
                _meshingSemaphore.Release();
            }
        });
    }

    public ChunkData GetChunkDataSafely(Vector3I gridPos)
    {
        if (_chunks.TryGetValue(gridPos, out var chunk))
            return chunk.ChunkData;
        return null;
    }

    // -------------------------------------------------------------------------
    // Coordinate helpers
    // -------------------------------------------------------------------------

    // Correct floor division for negative coordinates —
    // voxel -1 maps to chunk -1, not chunk 0.
    public Vector3I ChunkToVoxelPosition(Vector3I pos) => new(
        pos.X * ChunkData.SIZE,
        pos.Y * ChunkData.SIZE,
        pos.Z * ChunkData.SIZE
    );
    
    public Vector3I VoxelToChunkPosition(Vector3I pos) => new(
        FloorDiv(pos.X, ChunkData.SIZE),
        FloorDiv(pos.Y, ChunkData.SIZE),
        FloorDiv(pos.Z, ChunkData.SIZE)
    );

    public Vector3I GlobalToLocal(Vector3I pos)
    {
        var grid = VoxelToChunkPosition(pos);
        var local = pos - grid * ChunkData.SIZE;
        // local should always be 0..ChunkSize-1
        Debug.Assert(local.X >= 0 && local.X < ChunkData.SIZE, $"Bad local X: {local.X} from {pos}");
        return local;
    }
    
    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------
    
    private ChunkDataContainer GetOrCreateContainer(Vector3I gridPos)
    {
        bool added = false;
        var container = _pendingData.GetOrAdd(gridPos, _ =>
        {
            added = true;
            return new ChunkDataContainer { Position = (Vector3)(gridPos * ChunkData.SIZE) };
        });

        if (added) Interlocked.Increment(ref _pendingDataCount);
        return container;
    }

    private static int FloorDiv(int a, int b) =>
        a / b - (a % b != 0 && (a ^ b) < 0 ? 1 : 0);
}