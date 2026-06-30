using Godot;

[GlobalClass]
public abstract partial class TerrainNoise : Resource
{
    // Initializing FastNoiseLite directly, matching your GDScript default
    [Export]
    public FastNoiseLite Noise { get; set; } = new FastNoiseLite();

    public string Name { get; set; } = "noName";

    // Virtual methods allow child classes to override them, 
    // while providing a default fallback implementation.
    public virtual float GetHeight(Vector2 position, int maxHeight)
    {
        return 0f;
    }

    public virtual bool HasVoxel(Vector3 position)
    {
        return false;
    }
}