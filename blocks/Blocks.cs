using VoxelGame.util;
using Godot;

namespace VoxelGame.blocks;

public static class Blocks
{
    private static Block Register(string id, Block block) =>
        GameRegistry.Instance.BlockRegistry.Register(new ResourceLocation(id), block);

    public static readonly Block Air      = Register("air",       new Block(new Block.Properties().NoCollision()));
    public static readonly Block Limestone = Register("limestone", new Block(new Block.Properties().Strength(5f)));
    public static readonly Block Dirt      = Register("dirt",      new Block(new Block.Properties().Strength(0.6f)));
    public static readonly Block RockyDirt = Register("rocky_dirt",new Block(new Block.Properties().Strength(0.6f)));
    public static readonly Block Grass     = Register("grass",     new Block(new Block.Properties().Strength(0.6f)));
    public static readonly Block Test = Register("test",      new Block(new Block.Properties().Strength(6f)));

    public static void Poke()
    {
        _ = Blocks.Air;
    }
}