using System.Linq;
using Godot;
using VoxelGame;
using VoxelGame.blocks;
using VoxelGame.client;

public partial class Main : Node3D
{
    public static Main Instance { get; set; }
    
    public World CurrentWorld { get; set; }


    public override void _Ready()
    {
        Instance = this;
        CurrentWorld = (GD.Load<PackedScene>("res://world/world.tscn")).Instantiate<World>();
        
        AddChild(CurrentWorld);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
            GetTree().Quit();
    }
    
}