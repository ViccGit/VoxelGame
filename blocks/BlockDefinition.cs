using Godot;
using System.Collections.Generic;
using VoxelGame.util;

[GlobalClass]
public partial class BlockDefinition : RefCounted, Registerable
{
	public List<BlockCollisionBox> CollisionBoxes { get; set; } = new();
	public ResourceLocation RegistryName { get; set; }
	public Godot.Collections.Array<Godot.Collections.Dictionary> GetCollisionBoxesGD()
	{
		var result = new Godot.Collections.Array<Godot.Collections.Dictionary>();
		foreach (var box in CollisionBoxes)
		{
			var dict = new Godot.Collections.Dictionary();
			// Convert Blockbench 0-16 scale to Godot local unit scale (meters)
			dict["from"] = new Vector3(box.From[0], box.From[1], box.From[2]) / 16.0f;
			dict["to"]   = new Vector3(box.To[0],   box.To[1],   box.To[2]) / 16.0f;
			result.Add(dict);
		}
		return result;
	}
	
	public class BlockCollisionBox
	{
		public float[] From { get; set; }
		public float[] To   { get; set; }

		public Vector3 FromVec => new(From[0], From[1], From[2]);
		public Vector3 ToVec   => new(To[0],   To[1],   To[2]);
	}
	
}
