using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;
using VoxelGame.util;

public abstract class RegistryBase<T> where T : Registerable
{
    protected readonly Dictionary<ResourceLocation, T> Entries = new();

    public IReadOnlyDictionary<ResourceLocation, T> AllEntries => Entries;

    public bool Contains(ResourceLocation id) => Entries.ContainsKey(id);

    protected bool TryRegisterInternal(ResourceLocation id, T entry)
    {
        if (!Entries.TryAdd(id, entry))
        {
            GD.PrintErr($"[{GetType().Name}] Duplicate registration: {id}");
            return false;
        }

        entry.RegistryName = id;
        OnRegistered(id, entry);
        return true;
    }

    // Returns T directly, meaning BlockRegistry won't have to cast!
    protected T? GetInternal(ResourceLocation id) => 
        Entries.GetValueOrDefault(id);

    protected bool TryGetInternal(ResourceLocation id, [NotNullWhen(true)] out T? entry) => 
        Entries.TryGetValue(id, out entry);

    protected virtual void OnRegistered(ResourceLocation id, T entry) { }
}