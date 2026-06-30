using System.Collections.Generic;
using VoxelGame.util;

namespace VoxelGame.terrain.biome;

public class BiomeDefinition : Registerable
{
    public ResourceLocation RegistryName { get; set; }
    
    public float TemperatureCenter;
    public float HumidityCenter;
 
    // Terrain shape
    public float BaseHeightRatio = 0.45f; // fraction of MaxHeight for sea-level-ish baseline
    public float HeightAmplitude = 0.10f; // how much hills vary above/below baseline
    public float TerrainRoughness = 1f;   // multiplier on 3D density noise amplitude (overhangs/cliffs)
    
    // CaveThreshold: ridged noise must exceed this to carve air.
    //   Higher = rarer/sparser caves
    //   Lower  = more frequent/larger caverns
    // CaveFrequency: how "zoomed in" the cave noise is — higher = tighter,
    //   more winding tunnels; lower = broader, sweeping caverns.
    public float CaveThreshold = 0.62f;
    public float CaveFrequency = 0.045f;
 
    // Below this world Y, caves stop
    public int CaveFloorY = 4;
    
    public List<ResourceLocation> SurfaceDecorations { get; set; } = new();
    public List<ResourceLocation> UndergroundDecorations { get; set; } = new();
    
    public BiomeVisuals BiomeVisuals { get; set; } = new();
    
    public List<StrataLayer> Layers { get; set; } = new();

    // The filler block used when all defined layers run out (usually Stone)
    public Block BaseBlock { get; set; }

    // What to replace the top layer with if it generates underwater (e.g., Sand/Gravel)
    public Block UnderwaterSurfaceBlock { get; set; }
    
    public Block LiquidBlock { get; set; }

    public record StrataLayer(Block block, int depth);
}