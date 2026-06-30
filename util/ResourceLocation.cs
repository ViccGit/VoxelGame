namespace VoxelGame.util;

public class ResourceLocation(string mod, string name)
{
    public string Mod { get; } = mod;
    public string Name { get; } = name;

    public ResourceLocation(string fullName) : this(
        fullName.Contains(':') ? fullName.Split(':')[0] : "core",
        fullName.Contains(':') ? fullName.Split(':')[1] : fullName) 
    { }
    public string GetFullName() => $"{Mod}:{Name}";
}