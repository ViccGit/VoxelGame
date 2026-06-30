using Godot;

namespace VoxelGame.terrain.biome;

public class BiomeVisuals
{
    public Color SkyColor { get; set; } = new Color(0.4f, 0.6f, 1.0f);
    public Color FogColor { get; set; } = new Color(0.6f, 0.7f, 0.8f);
    public Color WaterColor { get; set; } = new Color(0.1f, 0.3f, 0.8f);
    
    public Color GrassTint { get; set; } = new Color(0.4f, 0.8f, 0.2f);
    public Color FoliageTint { get; set; } = new Color(0.3f, 0.7f, 0.1f);
}