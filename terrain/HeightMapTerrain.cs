using Godot;
using System;
using VoxelGame.blocks;

[GlobalClass]
public partial class HeightMapTerrain : TerrainAlgorithm
{
    public override string CreateName() =>
        $"HeightMapTerrain_{Noise?.Name ?? "noNoise"}_{MaxHeight}";
    public override void GenerateData(Vector3 position, Noise biomeNoise, ChunkData chunk)
    {
        int chunkSize = chunk.GetSize();

        float baseHeightRatio = 0.45f;
        float variation       = 0.10f;

        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                var globalXZ = new Vector2(position.X + x, position.Z + z);

                float raw    = Noise.GetHeight(globalXZ, MaxHeight);
                float height = (baseHeightRatio + (raw - 0.5f) * variation) * MaxHeight;

                if (height < position.Y) continue;

                float localHeight    = height - position.Y;
                int   topY           = Math.Min((int)localHeight, chunkSize) - 1;

                for (int y = 0; y <= topY; y++)
                {
                    float depth = height - (y + position.Y);

                    Block block;
                    if (depth < 2)
                        block = Blocks.Grass;
                    else if (depth <= 5f)
                        block = Blocks.Dirt;
                    else if (depth <= 15f)
                        block = Blocks.RockyDirt;   // swap for Blocks.Gravel later
                    else
                        block = Blocks.Limestone;

                    chunk.AddVoxel(x, y, z, block);
                }
            }
        }
    }
}