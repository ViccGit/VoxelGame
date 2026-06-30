using Godot;
using System.Collections.Generic;
using VoxelGame.client;
using VoxelGame.util;

public class ModelRegistry
{
    private readonly Dictionary<string, BlockModel> _cachedModels = new();

    public BlockModel GetOrLoadModel(string modelPath)
    {
        if (_cachedModels.TryGetValue(modelPath, out var cached))
            return cached;

        ResourceLocation location = new ResourceLocation(modelPath);
        string fullResPath = $"res://assets/{location.Mod}/models/{location.Name}.json";
        BlockModel newModel = new BlockModel(fullResPath);
        _cachedModels[modelPath] = newModel;

        if (newModel.UnbakedData != null && !string.IsNullOrEmpty(newModel.UnbakedData.Parent))
        {
            var parentModel = GetOrLoadModel(newModel.UnbakedData.Parent);
            if (parentModel?.UnbakedData != null)
                MergeParentIntoChild(newModel.UnbakedData, parentModel.UnbakedData);
        }

        return newModel;
    }

    // Child overrides parent — textures merge, elements inherited if child has none
    private void MergeParentIntoChild(BlockModelData child, BlockModelData parent)
    {
        if (child.Elements.Count == 0 && parent.Elements.Count > 0)
        {
            // Deep copy — don't share FaceData instances between blocks
            foreach (var element in parent.Elements)
            {
                var copy = new ElementData
                {
                    From    = (float[])element.From.Clone(),
                    To      = (float[])element.To.Clone(),
                    Comment = element.Comment
                };

                foreach (var (faceName, face) in element.Faces)
                {
                    copy.Faces[faceName] = new FaceData
                    {
                        Texture  = face.Texture,
                        Uv       = face.Uv != null ? (float[])face.Uv.Clone() : null,
                        Cullface = face.Cullface,
                        Rotation = face.Rotation
                        // BakedLayer intentionally not copied — assigned fresh per block
                    };
                }

                child.Elements.Add(copy);
            }
        }

        foreach (var (key, value) in parent.Textures)
            if (!child.Textures.ContainsKey(key))
                child.Textures[key] = value;
    }
    
    
}