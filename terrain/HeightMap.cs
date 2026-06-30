using Godot;

[GlobalClass]
public partial class HeightMap : TerrainNoise
{
    // C# Constructor handles initial naming setup
    public HeightMap()
    {
        Name = "HeightMap";
    }

    public override float GetHeight(Vector2 position, int maxHeight)
    {
        // Fractional Brownian Motion (fBm) / Layered Octaves
        float n = (
            Noise.GetNoise2D(position.X, position.Y)
            + 0.5f * Noise.GetNoise2D(position.X * 2f, position.Y * 2f)
            + 0.25f * Noise.GetNoise2D(position.X * 4f, position.Y * 4f)
        ) / 1.75f;

        // Normalizes the noise value from [-1, 1] to [0, 1]
        return (n + 1.0f) / 2.0f;
    }
}