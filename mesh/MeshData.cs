using Godot;
using System.Collections.Generic;

[GlobalClass]
public partial class MeshData : Resource
{
	private Godot.Collections.Array surfaceArray = [];
	public List<Vector3> vertices = new();
	public List<Vector3> normals = new();
	public List<Vector2> uvs = new();
	public List<Vector2> uvs2 = new();  // stores texture layer index
	public List<int> indices = new();
	public List<Color> colors = new();

	public MeshData() => surfaceArray.Resize((int)Mesh.ArrayType.Max);

	public void AddVertex(Vector3 vertex, Vector3 normal, Vector2 uv, Vector2 uv2, float ao)
	{
		vertices.Add(vertex);
		normals.Add(normal);
		uvs.Add(uv);
		uvs2.Add(uv2);
		colors.Add(new Color(ao, ao, ao, 1f));
	}

	public void AddQuadIndices()
	{
		int i = vertices.Count - 4;
		indices.Add(i);     indices.Add(i + 1); indices.Add(i + 2);
		indices.Add(i);     indices.Add(i + 2); indices.Add(i + 3);
	}

	public void Commit()
	{
		surfaceArray[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
		surfaceArray[(int)Mesh.ArrayType.Normal] = normals.ToArray();
		surfaceArray[(int)Mesh.ArrayType.TexUV]  = uvs.ToArray();
		surfaceArray[(int)Mesh.ArrayType.TexUV2] = uvs2.ToArray();
		surfaceArray[(int)Mesh.ArrayType.Color]   = colors.ToArray();
		surfaceArray[(int)Mesh.ArrayType.Index]  = indices.ToArray();
	}

	public bool IsEmpty() => vertices.Count == 0;
	public Godot.Collections.Array GetSurfaceArray() => surfaceArray;

	public void Reset()
	{
		vertices.Clear(); normals.Clear();
		uvs.Clear(); uvs2.Clear();
		colors.Clear(); indices.Clear();
		surfaceArray.Clear();
		surfaceArray.Resize((int)Mesh.ArrayType.Max);
	}
}
