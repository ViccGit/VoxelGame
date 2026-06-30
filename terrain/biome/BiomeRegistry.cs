using Godot;
using System;
using VoxelGame.terrain.biome;
using VoxelGame.util;

public partial class BiomeRegistry : RegistryBase<BiomeDefinition>
{
	public BiomeDefinition Register(ResourceLocation id, BiomeDefinition biome)
	{
		if (!TryRegisterInternal(id, biome))
			return GetInternal(id)!;
        
		return biome;
	}
}
