public interface IChunkVoxelSource
{
    int GetSize();
    bool IsEmpty();
    int GetBlockId(int x, int y, int z);
    float GetBreakProgress(int x, int y, int z);
}