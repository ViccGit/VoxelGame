using Godot;
using VoxelGame.blocks;
using VoxelGame.entities;

[GlobalClass]
public partial class GameRegistry : Node
{
    // Expose registries as typed properties — other systems grab these directly
    public BlockRegistry BlockRegistry { get; private set; } = new BlockRegistry();
    //public ItemRegistry  Items  { get; private set; } = new ItemRegistry();
    public TextureRegistry Textures { get; private set; }
    public EntityRegistry Entities { get; private set; } = new();
    public ModelRegistry Models { get; private set; } = new();


    // Static accessor so any system can do GameRegistry.Instance.Blocks
    public static GameRegistry Instance { get; private set; }

    public override void _Ready()
    {
        Instance = this;
        Textures = (TextureRegistry)GetNode("/root/TextureRegistryInstance");

        Textures.ScanModFolders();

        Blocks.Poke();
    
        foreach (var (id, block) in BlockRegistry.AllEntries)
        {
            var model = ((Block)block).BlockProperties.Model;
            if (model == null)
            {
                ((Block)block).BlockProperties.Model = Models.GetOrLoadModel(((Block)block).RegistryName.GetFullName());
            }
        }

        GD.Print($"[GameRegistry] Registered {GameRegistry.Instance.BlockRegistry.AllEntries.Count} blocks");
        GameRegistry.Instance.BlockRegistry.BakeRegistry();
        //GameRegistry.Instance.Entities.LoadAll();
        
    }
}