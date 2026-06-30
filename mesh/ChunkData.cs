using Godot;
using VoxelGame.blocks;

[GlobalClass]
public partial class ChunkData : Resource, IChunkVoxelSource
{
    public const int AIR  = 0;
    public const int SIZE = 16;

    private readonly ushort[]  _voxels      = new ushort[SIZE * SIZE * SIZE];
    public readonly float[] breakProgress =  new float[SIZE * SIZE * SIZE];
    private readonly ImageTexture3D _dataTexture = new();
    private readonly Godot.Collections.Array<Image> _images = new();
    private int _voxelCount;

    public ChunkData()
    {
        for (int i = 0; i < SIZE; i++)
            _images.Add(Image.CreateEmpty(SIZE, SIZE, false, Image.Format.Rg8));

        _dataTexture.Create(_images[0].GetFormat(), SIZE, SIZE, SIZE, false, _images);
    }

    public int  GetSize()  => SIZE;
    public bool IsEmpty()  => _voxelCount == 0;

    public Texture3D GetDataTexture()
    {
        _dataTexture.Update(_images);
        return _dataTexture;
    }

    public Block GetBlock(int x, int y, int z)
    {
        int id = GetBlockId(x, y, z);
        return id == AIR ? null : GameRegistry.Instance.BlockRegistry.GetBlockById(id);
    }

    public int GetBlockId(int x, int y, int z)
    {
        if (OutOfBounds(x, y, z)) return AIR;
        return _voxels[Index(x, y, z)];
    }

    public void AddVoxel(int x, int y, int z, Block block) =>
        AddVoxelById(x, y, z, block == null ? AIR : GameRegistry.Instance.BlockRegistry.GetNumericalId(block));

    public void AddVoxelById(int x, int y, int z, int blockId)
    {
        if (OutOfBounds(x, y, z)) return;

        int idx = Index(x, y, z);
        int existing = _voxels[idx];
        if (existing == blockId) return;

        _voxels[idx] = (ushort)blockId;

        if      (existing == AIR && blockId != AIR) _voxelCount++;
        else if (existing != AIR && blockId == AIR) _voxelCount--;

        _images[y].SetPixel(x, z, new Color((blockId >> 8) / 255f, (blockId & 0xFF) / 255f, 0, 0));
    }

    public void SetBreakProgress(int x, int y, int z, float stage)
    {
        if (GetBlockId(x, y, z) == AIR)
            return;
        
        if (OutOfBounds(x, y, z)) return;

        breakProgress[Index(x, y, z)] = Mathf.Clamp(stage, 0, 1);
    }
    
    public float GetBreakProgress(int x, int y, int z)
    {
        if (GetBlockId(x, y, z) == AIR)
            return 0;
        
        if (OutOfBounds(x, y, z)) return 0;

        return breakProgress[Index(x, y, z)];
    }
    
    public void RemoveVoxel(int x, int y, int z)
    {
        if (GetBlockId(x, y, z) != AIR)
            AddVoxelById(x, y, z, AIR);
    }

    private static bool OutOfBounds(int x, int y, int z) =>
        x < 0 || y < 0 || z < 0 || x >= SIZE || y >= SIZE || z >= SIZE;

    private static int Index(int x, int y, int z) =>
        x + z * SIZE + y * SIZE * SIZE;

    public ChunkDataSnapshot CloneForMeshing() =>
        new ChunkDataSnapshot(_voxels, breakProgress, _voxelCount);
    
    public sealed class ChunkDataSnapshot : IChunkVoxelSource
    {
        private readonly ushort[] _voxels;
        private readonly float[]  _breakProgress;
        private readonly int      _voxelCount;

        public ChunkDataSnapshot(ushort[] voxels, float[] breakProgress, int voxelCount)
        {
            _voxels = new ushort[voxels.Length];
            System.Array.Copy(voxels, _voxels, voxels.Length);

            _breakProgress = new float[breakProgress.Length];
            System.Array.Copy(breakProgress, _breakProgress, breakProgress.Length);

            _voxelCount = voxelCount;
        }

        public int  GetSize() => ChunkData.SIZE;
        public bool IsEmpty() => _voxelCount == 0;

        public int GetBlockId(int x, int y, int z)
        {
            if (OutOfBounds(x, y, z)) return ChunkData.AIR;
            return _voxels[Index(x, y, z)];
        }

        public float GetBreakProgress(int x, int y, int z)
        {
            if (OutOfBounds(x, y, z)) return 0;
            return _breakProgress[Index(x, y, z)];
        }

        private static bool OutOfBounds(int x, int y, int z) =>
            x < 0 || y < 0 || z < 0 || x >= ChunkData.SIZE || y >= ChunkData.SIZE || z >= ChunkData.SIZE;

        private static int Index(int x, int y, int z) =>
            x + z * ChunkData.SIZE + y * ChunkData.SIZE * ChunkData.SIZE;
    }
}