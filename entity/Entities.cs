using VoxelGame.entities;
using VoxelGame.util;

public static class Entities
{
    private static EntityDefinition Register(string id, EntityDefinition def) =>
        GameRegistry.Instance.Entities.Register(new ResourceLocation(id), def);

    /*public static readonly EntityDefinition Zombie = Register("zombie",
        new EntityDefinition(new EntityDefinition.Properties()
            .Health(20f)
            .Speed(3.5f)
            .Hostile()
            .Texture("res://mods/game/textures/zombie.png")
            .Model<ZombieModel>()
        )
    );*/

    public static readonly EntityDefinition Player = Register("player",
        new EntityDefinition(new EntityDefinition.Properties()
            .Health(20f)
            .Speed(5f)
            //.Texture("res://mods/game/textures/player.png")
            //.Model<PlayerModel>()
        )
    );
}