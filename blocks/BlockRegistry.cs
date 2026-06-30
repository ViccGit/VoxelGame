using Godot;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using VoxelGame.util;

public class BlockRegistry : RegistryBase<Block>
{
    private readonly List<Block> blocksByNumericalId = new();
    private readonly Dictionary<Block, int> blockToNumerical = new();

    public Texture2DArray? TextureArray { get; private set; }
    private readonly Dictionary<string, int> textureLayerMap = new();

    public Block Register(ResourceLocation id, Block block)
    {
        if (!TryRegisterInternal(id, block))
            return GetInternal(id)!;

        int numId = blocksByNumericalId.Count;
        blocksByNumericalId.Add(block);
        blockToNumerical[block] = numId;
        
        return block;
    }

    public int GetNumericalId(Block block) =>
        blockToNumerical.GetValueOrDefault(block, 0);
    
    public Block? Get(ResourceLocation id) => GetInternal(id);
    
    public bool TryGet(ResourceLocation id, [NotNullWhen(true)] out Block? block) =>
        TryGetInternal(id, out block);

    public Block? GetBlockById(int numericalId)
    {
        if (numericalId >= 0 && numericalId < blocksByNumericalId.Count)
            return blocksByNumericalId[numericalId];
            
        return null;
    }

    public int GetTextureLayerFromPath(string absolutePath) =>
        textureLayerMap.GetValueOrDefault(absolutePath, 0);

    public void BakeRegistry()
    {
        var uniqueTexturePaths = new HashSet<string>
        {
            "res://assets/core/textures/block/air.png"
        };

        foreach (var block in blocksByNumericalId)
        {
            var model = block.BlockProperties?.Model;
            if (model?.UnbakedData == null) continue;

            block.CollisionBoxes.Clear();
            if (block.BlockProperties.IsFullCube)
            {
                block.CollisionBoxes.Add(new BlockDefinition.BlockCollisionBox
                {
                    From = new[] { 0f, 0f, 0f },
                    To = new[] { 16f, 16f, 16f }
                });
            }
            else
            {
                foreach (var element in model.UnbakedData.Elements)
                {
                    block.CollisionBoxes.Add(new BlockDefinition.BlockCollisionBox
                    {
                        From = element.From,
                        To = element.To
                    });
                }
            }

            foreach (var element in model.UnbakedData.Elements)
            foreach (var face in element.Faces.Values)
            {
                string path = model.GetTexturePath(face.Texture);
                if (!string.IsNullOrEmpty(path))
                    uniqueTexturePaths.Add(path);
            }
        }

        var orderedPaths = uniqueTexturePaths.ToList();
        
        textureLayerMap.Clear();
        for (int i = 0; i < orderedPaths.Count; i++)
        {
            textureLayerMap[orderedPaths[i]] = i;
        }

        foreach (var block in blocksByNumericalId)
        {
            var model = block.BlockProperties?.Model;
            if (model?.UnbakedData == null) continue;

            foreach (var element in model.UnbakedData.Elements)
            foreach (var face in element.Faces.Values)
            {
                string path = model.GetTexturePath(face.Texture);
                face.BakedLayer = textureLayerMap[path]; 
            }
            
            model.Bake(this);
        }

        BakeTextureArray(orderedPaths);
    }

    private void BakeTextureArray(List<string> paths)
    {
        var images = new Godot.Collections.Array<Image>();

        foreach (string path in paths)
        {
            if (GD.Load<Texture2D>(path) is { } tex)
            {
                var img = tex.GetImage();
                if (img.GetFormat() != Image.Format.Rgba8)
                    img.Convert(Image.Format.Rgba8);
                    
                images.Add(img);
            }
            else
            {
                GD.PrintErr($"[BlockRegistry] Missing texture: {path}");
            }
        }

        if (images.Count > 0)
        {
            TextureArray = new Texture2DArray();
            TextureArray.CreateFromImages(images);
        }
    }
}