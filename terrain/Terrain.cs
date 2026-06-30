using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

[GlobalClass]
public partial class Terrain : Node3D
{
    public readonly Vector3I Dimensions = new(1280, 640, 1280);
    [Export] public bool Wireframe
    {
        get => _wireframe;
        set { _wireframe = value; ApplyWireframe(); }
    }
    
    public Vector3I ChunkBounds { get; private set; }
    public List<Vector3I> InitialChunkPositions { get; private set; } = new();

    public int InitialLoadRadius = 8;

    private bool _wireframe;
    private ChunkManager _chunkManager;
    private Task _generationTask;
    
    private int _initialMinY;
    private int _initialMaxY;

    [Signal] public delegate void GenerationCompleteEventHandler();

    public override void _Ready()
    {
        _chunkManager = GetNode<ChunkManager>("ChunkManager");
        _chunkManager.TerrainAlgorithm.MaxHeight = Dimensions.Y;
        ChunkBounds = Dimensions / ChunkData.SIZE;
        
        int surfaceChunkY = (int)Mathf.Clamp(ChunkBounds.Y * 0.45f, 0, ChunkBounds.Y - 1);
        _initialMinY = Mathf.Max(0, (surfaceChunkY - InitialLoadRadius) * ChunkData.SIZE);
        _initialMaxY = Mathf.Min(Dimensions.Y, (surfaceChunkY + InitialLoadRadius + 1) * ChunkData.SIZE) - 1;
        
        ApplyWireframe();
    }

    public void StartGeneration()
    {
        GD.Print("[Terrain] StartGeneration called");
    
        _generationTask = Task.Run(GenerateChunkData)
            .ContinueWith(t =>
            {
                if (t.IsFaulted)
                    GD.PrintErr($"[Terrain] Generation failed: {t.Exception?.Flatten().InnerException}");
                else
                    CallDeferred(GodotObject.MethodName.EmitSignal, SignalName.GenerationComplete);
            });
    }

    private void GenerateChunkData()
    {
        var numChunks = ChunkBounds;
        GD.Print(numChunks);
        int surfaceChunkY = (int)Mathf.Clamp(numChunks.Y * 0.45f, 0, numChunks.Y - 1);
        var center = new Vector3I(numChunks.X / 2, surfaceChunkY, numChunks.Z / 2);

        var positions = new List<Vector3I>();

        for (int x = -InitialLoadRadius; x <= InitialLoadRadius; x++)
        for (int z = -InitialLoadRadius; z <= InitialLoadRadius; z++)
        {
            if (x * x + z * z > InitialLoadRadius * InitialLoadRadius) continue;

            int gx = center.X + x;
            int gz = center.Z + z;
            if (gx < 0 || gx >= numChunks.X || gz < 0 || gz >= numChunks.Z) continue;

            for (int y = -InitialLoadRadius; y <= InitialLoadRadius; y++)
            {
                int gy = center.Y + y;
                if (gy < 0 || gy >= numChunks.Y) continue;

                positions.Add(new Vector3I(gx, gy, gz));
            }
        }

        InitialChunkPositions.AddRange(positions);

        Parallel.ForEach(positions, pos => _chunkManager.GenerateChunkData(pos));
    }

    public Vector3 GetSpawnPosition()
    {
        int centerX    = Dimensions.X / 2;
        int centerZ    = Dimensions.Z / 2;
        int scanRadius = 5;

        var bestPos    = Vector3.Zero;
        int bestHeight = -1;

        for (int x = centerX - scanRadius; x < centerX + scanRadius; x++)
        for (int z = centerZ - scanRadius; z < centerZ + scanRadius; z++)
        {
            int y = FindSurfaceY(x, z, _initialMaxY, _initialMinY);
            if (y > bestHeight)
            {
                bestHeight = y;
                bestPos    = new Vector3(x, y + 2, z);
            }
        }

        // Fallback if nothing solid was found in range
        if (bestHeight < 0)
            bestPos = new Vector3(centerX, (_initialMinY + _initialMaxY) * 0.5f, centerZ);

        return bestPos;
    }

    public int FindSurfaceY(int worldX, int worldZ, int maxY, int minY)
    {
        int chunkSize = ChunkData.SIZE;

        var baseVoxel = new Vector3I(worldX, 0, worldZ);
        var gridXZ    = _chunkManager.VoxelToChunkPosition(baseVoxel);
        var localXZ   = _chunkManager.GlobalToLocal(baseVoxel);

        int cachedChunkY = int.MinValue;
        Chunk cachedChunk = null;

        for (int y = maxY; y >= minY; y--)
        {
            int chunkY = y / chunkSize;
            if (chunkY != cachedChunkY)
            {
                cachedChunk  = _chunkManager.GetChunkFromGridPos(new Vector3I(gridXZ.X, chunkY, gridXZ.Z));
                cachedChunkY = chunkY;
            }

            if (cachedChunk == null) continue;

            int localY = y - chunkY * chunkSize;
            var block  = cachedChunk.ChunkData.GetBlock(localXZ.X, localY, localXZ.Z);
            if (block != null) return y;
        }

        return -1; // not found — caller decides fallback
    }
    
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        //if (@event.IsActionPressed("wireframe"))
        //    Wireframe = !Wireframe;
    }

    public override void _ExitTree()
    {
        _generationTask?.Wait();
    }

    private void ApplyWireframe()
    {
        if (!IsInsideTree()) return;
        GetViewport().DebugDraw = _wireframe
            ? Viewport.DebugDrawEnum.Wireframe
            : Viewport.DebugDrawEnum.Disabled;
    }
}