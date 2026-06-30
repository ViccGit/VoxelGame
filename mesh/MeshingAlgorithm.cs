// MeshingAlgorithm.cs
using Godot;
using System.Collections.Generic;
using VoxelGame.client;
using VoxelGame.terrain;

[GlobalClass]
public abstract partial class MeshingAlgorithm : Resource
{
	public enum Face { BOTTOM, FRONT, RIGHT, TOP, LEFT, BACK }
	public string Name = "noName";

	// Set by ChunkManager after registry is ready
	public BlockRegistry Registry { get; set; }
	
	protected static int FaceToLayerIndex(Face face) => face switch
	{
		Face.TOP    => 0,
		Face.BOTTOM => 1,
		Face.BACK   => 2,
		Face.FRONT  => 3,
		Face.RIGHT  => 4,
		Face.LEFT   => 5,
		_ => 0
	};

	protected Vector3[] cubeVertices = [
		new Vector3(0, 0, 1),
		new Vector3(1, 0, 1),
		new Vector3(1, 0, 0),
		new Vector3(0, 0, 0),
		new Vector3(0, 1, 1),
		new Vector3(1, 1, 1),
		new Vector3(1, 1, 0),
		new Vector3(0, 1, 0)
	];

	public static readonly Dictionary<Face, Vector3> faceNormals = new()
	{
		{ Face.TOP,    Vector3.Up },
		{ Face.BOTTOM, Vector3.Down },
		{ Face.RIGHT,  Vector3.Right },
		{ Face.LEFT,   Vector3.Left },
		{ Face.FRONT,  Vector3.Back },
		{ Face.BACK,   Vector3.Forward }
	};

	public class MeshingContext
	{
		public IChunkVoxelSource CenterChunk;
		public IChunkVoxelSource NorthChunk; // +Z
		public IChunkVoxelSource SouthChunk; // -Z
		public IChunkVoxelSource EastChunk;  // +X
		public IChunkVoxelSource WestChunk;  // -X
		public IChunkVoxelSource UpChunk;    // +Y
		public IChunkVoxelSource DownChunk;  // -Y
	}
	
	public abstract void GenerateMesh(MeshingContext context, MeshData meshData, Vector3 worldOffset);
	
	public ChunkDataContainer ComputeMeshArrays(MeshData meshData)
	{
		// Convert standard C# List elements to flat native arrays 
		// before the handover to completely avoid cross-thread data corruption.
		return new ChunkDataContainer
		{
			Vertices = meshData.vertices.ToArray(),
			Indices = meshData.indices.ToArray(),
			Normals = meshData.normals.ToArray(),
			UVs = meshData.uvs.ToArray(),
			UV2s = meshData.uvs2.ToArray(),
			Colors = meshData.colors.ToArray()
		};
	}
}
