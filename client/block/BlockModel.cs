using Godot;
using VoxelGame.util;

namespace VoxelGame.client;

using System.Collections.Generic;

public class BlockModelData
{
    public string Parent { get; set; }
    public Dictionary<string, string> Textures { get; set; } = new();
    public List<ElementData> Elements { get; set; } = new();
}

public class ElementData
{
    public string Comment { get; set; } // Maps to __comment
    public float[] From { get; set; }   // Array of 3 floats [x, y, z]
    public float[] To { get; set; }     // Array of 3 floats [x, y, z]
    public Dictionary<string, FaceData> Faces { get; set; } = new();
}

public class FaceData
{
    public float[] Uv { get; set; }     // Array of 4 floats [u1, v1, u2, v2]
    public string Texture { get; set; } // e.g. "#body"
    public int Rotation { get; set; }   // 0, 90, 180, 270
    public string Cullface { get; set; }
    public int     BakedLayer { get; set; }
}
public class BlockModel
{
    // Temporary raw data used ONLY during configuration loading
    public BlockModelData UnbakedData { get; private set; }
    private readonly string _rawPath;

    // The optimized runtime representation mapped by face direction
    public Dictionary<string, List<BakedQuad>> BakedFaces { get; private set; } = new();

    public BlockModel(string path)
    {
        _rawPath = path;
        UnbakedData = BlockModelParser.Parse(path);
    }

    /// <summary>
    /// Turns abstract JSON layout into hardcoded spatial geometry.
    /// Called during the registry freezing phase!
    /// </summary>
    public void Bake(BlockRegistry registry)
    {
        
        if (UnbakedData == null) return;

        // Initialize lists for all 6 possible face orientations
        string[] faces = { "up", "down", "north", "south", "east", "west" };
        foreach (var f in faces) BakedFaces[f] = new List<BakedQuad>();
        
        foreach (var element in UnbakedData.Elements)
        {
            // Calculate spatial metrics once
            Vector3 fromMeter = new Vector3(element.From[0], element.From[1], element.From[2]) / 16.0f;
            Vector3 toMeter = new Vector3(element.To[0], element.To[1], element.To[2]) / 16.0f;
            
            foreach (var (faceName, faceData) in element.Faces)
            {
                BakedQuad quad = new BakedQuad();
                quad.Normal = GetNormalFromKey(faceName);
                
                // Get the compiled integer texture array layer directly from the registry
                int layerIndex = faceData.BakedLayer;
                
                quad.TextureLayer = new Vector2(layerIndex, 0);

                // Hardcode corner geometry offsets relative to a 0,0,0 local origin
                quad.Vertices = CalculateVertices(faceName, fromMeter, toMeter);

                float u0 = 0f, v0 = 0f, u1 = 1f, v1 = 1f;
                if (faceData.Uv != null && faceData.Uv.Length >= 4)
                {
                    u0 = faceData.Uv[0] / 16f;
                    v0 = faceData.Uv[1] / 16f;
                    u1 = faceData.Uv[2] / 16f;
                    v1 = faceData.Uv[3] / 16f;
                }

                quad.UVs = faceName switch
                {
                    // up: verts go +X along row, +Z along column
                    "up"   => new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u1,v1), new Vector2(u0,v1) },

                    // down: verts go +X along row, -Z along column  
                    "down" => new[] { new Vector2(u0,v1), new Vector2(u1,v1), new Vector2(u1,v0), new Vector2(u0,v0) },

                    // north: verts go -X along row, -Y along column
                    "north" => new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u1,v1), new Vector2(u0,v1) },

                    // south: verts go +X along row, -Y along column
                    "south" => new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u1,v1), new Vector2(u0,v1) },

                    // east: verts go +Z along row, -Y along column
                    "east"  => new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u1,v1), new Vector2(u0,v1) },

                    // west: verts go -Z along row, -Y along column
                    "west"  => new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u1,v1), new Vector2(u0,v1) },

                    _ => new[] { new Vector2(u0,v0), new Vector2(u1,v0), new Vector2(u1,v1), new Vector2(u0,v1) }
                };
                
                BakedFaces[faceName].Add(quad);
            }
        }

        // Memory Optimization: Wipe out the unbaked JSON data completely! 
        // We don't need it anymore now that the geometry is baked.
        UnbakedData = null; 
    }

    public string GetTexturePath(string textureRef)
    {
        string resolved = textureRef;
        int maxDepth = 8; // prevent infinite loops

        while (resolved.StartsWith("#") && maxDepth-- > 0)
        {
            string key = resolved[1..];
            if (UnbakedData?.Textures.TryGetValue(key, out var mapped) == true)
                resolved = mapped;
            else
            {
                GD.PrintErr($"[BlockModel] Unresolved texture ref: {resolved} in {UnbakedData?.Textures.Keys}");
                return "";
            }
        }

        if (resolved.Contains(":"))
        {
            var parts = resolved.Split(":", 2);
            return $"res://assets/{parts[0]}/textures/{parts[1]}.png";
        }

        return $"res://assets/core/textures/{resolved}.png";
    }

    private Vector3 GetNormalFromKey(string key) => key switch
    {
        "up" => Vector3.Up, "down" => Vector3.Down,
        "east" => Vector3.Right, "west" => Vector3.Left,
        "north" => Vector3.Forward, "south" => Vector3.Back,
        _ => Vector3.Zero
    };

    private Vector3[] CalculateVertices(string faceName, Vector3 from, Vector3 to) => faceName switch
    {
        "up"    => new[] { new Vector3(from.X, to.Y, from.Z), new Vector3(to.X, to.Y, from.Z),
            new Vector3(to.X, to.Y, to.Z),     new Vector3(from.X, to.Y, to.Z) },

        "down"  => new[] { new Vector3(from.X, from.Y, to.Z), new Vector3(to.X, from.Y, to.Z),
            new Vector3(to.X, from.Y, from.Z), new Vector3(from.X, from.Y, from.Z) },

        "north" => new[] { new Vector3(to.X, to.Y, from.Z),   new Vector3(from.X, to.Y, from.Z),
            new Vector3(from.X, from.Y, from.Z),new Vector3(to.X, from.Y, from.Z) },

        "south" => new[] { new Vector3(from.X, to.Y, to.Z),   new Vector3(to.X, to.Y, to.Z),
            new Vector3(to.X, from.Y, to.Z),   new Vector3(from.X, from.Y, to.Z) },

        "east"  => new[] { new Vector3(to.X, to.Y, from.Z),   new Vector3(to.X, to.Y, to.Z),
            new Vector3(to.X, from.Y, to.Z),   new Vector3(to.X, from.Y, from.Z) },

        "west"  => new[] { new Vector3(from.X, to.Y, to.Z),   new Vector3(from.X, to.Y, from.Z),
            new Vector3(from.X, from.Y, from.Z),new Vector3(from.X, from.Y, to.Z) },

        _ => new Vector3[4]
    };
}
