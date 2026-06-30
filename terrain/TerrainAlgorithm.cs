using Godot;

[GlobalClass]
public abstract partial class TerrainAlgorithm : Resource
{
    public int MaxHeight { get; set; }
    [Export] public TerrainNoise Noise { get; set; }

    public abstract void GenerateData(Vector3 chunkOrigin, Noise biomeNoise, ChunkData chunk);
    public abstract string CreateName();

    public virtual int GetSurfaceHeight(int worldX, int worldZ) => 0;
}