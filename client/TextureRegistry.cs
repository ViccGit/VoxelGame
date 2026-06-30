using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class TextureRegistry : Node
{
    private readonly Dictionary<string, Texture2D> _textures = new();

    public void ScanModFolders()
    {
        const string assetsPath = "res://assets";

        foreach (string mod in DirAccess.GetDirectoriesAt(assetsPath))
        {
            string texturesPath = $"{assetsPath}/{mod}/textures";
            if (!DirAccess.DirExistsAbsolute(texturesPath)) continue;

            foreach (string file in DirAccess.GetFilesAt(texturesPath))
            {
                if (!file.EndsWith(".png") && !file.EndsWith(".jpg")) continue;

                string key      = $"{mod}:{file.GetBaseName()}";
                string fullPath = $"{texturesPath}/{file}";

                var texture = GD.Load<Texture2D>(fullPath);
                if (texture == null)
                {
                    GD.PrintErr($"[TextureRegistry] Failed to load: {fullPath}");
                    continue;
                }

                _textures[key] = texture;
            }
        }
    }

    public void Register(string key, Texture2D texture) =>
        _textures[key] = texture;

    public Texture2D Get(string key)
    {
        if (_textures.TryGetValue(key, out var tex)) return tex;
        GD.PrintErr($"[TextureRegistry] Missing texture: {key}");
        return null;
    }

    public bool Has(string key) => _textures.ContainsKey(key);
}