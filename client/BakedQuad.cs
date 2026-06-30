using Godot;

public class BakedQuad
{
    // Pre-calculated positions ready for the vertex buffer
    public Vector3[] Vertices { get; set; } = new Vector3[4];
    public Vector2[] UVs { get; set; } = new Vector2[4];
    
    // The layer index inside your Texture2DArray (X = slice index, Y = unused)
    public Vector2 TextureLayer { get; set; }
    public Vector3 Normal { get; set; }
}