

using Godot;

namespace VoxelGame.terrain;

public class ChunkDataContainer
{
    public ChunkData ChunkData { get; } = new();
    public Vector3   Position  { get; init; }
    
    public Vector3[] Vertices;
    public int[] Indices;
    public Vector3[] Normals;
    public Vector2[] UVs;
    public Vector2[] UV2s;
    public Color[] Colors;
}