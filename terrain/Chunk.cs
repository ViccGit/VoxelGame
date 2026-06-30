using System.Collections.Generic;
using Godot;
using VoxelGame.terrain;

public partial class Chunk : StaticBody3D
{
    [Export] public MeshingAlgorithm MeshingAlgorithm { get; set; }

    public bool HasCollision { get; private set; } = false;

    private CollisionShape3D _collisionShape;

    private MeshInstance3D   _meshInstance;

    private readonly FastNoiseLite _biomeNoise = new();
    private readonly MeshData      _meshData   = new();
    public bool HasMesh { get; set; }

    public ChunkData ChunkData { get; set; } = new();

    public override void _Ready()
    {
        _collisionShape = GetNode<CollisionShape3D>("CollisionShape3D");
        _meshInstance   = GetNode<MeshInstance3D>("MeshInstance3D");
        
        if (_meshInstance.Mesh == null)
        {
            _meshInstance.Mesh = new ArrayMesh();
        }
    }

    public void GenerateData(TerrainAlgorithm terrain) =>
        terrain.GenerateData(Position, _biomeNoise, ChunkData);

    public void RemoveVoxel(Vector3I pos) =>
        ChunkData.RemoveVoxel(pos.X, pos.Y, pos.Z);

    public Block GetBlockAt(Vector3I pos)
    {
        int size = ChunkData.GetSize();
        if (pos.X < 0 || pos.X >= size ||
            pos.Y < 0 || pos.Y >= size ||
            pos.Z < 0 || pos.Z >= size)
            return null;

        return ChunkData.GetBlock(pos.X, pos.Y, pos.Z);
    }
    private void CommitMesh()
    {
        _meshData.Commit();

        if (_meshInstance.Mesh is not ArrayMesh arrayMesh) return;

        var surfaceArray = _meshData.GetSurfaceArray();
        if (surfaceArray == null) return;

        var vertices = surfaceArray[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        if (vertices == null || vertices.Length == 0) return;

        arrayMesh.ClearSurfaces();
        arrayMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, surfaceArray);

        if (arrayMesh.GetSurfaceCount() > 0)
            _meshInstance.SetSurfaceOverrideMaterial(0, Main.Instance.CurrentWorld.ChunkManager.Mat);

        BuildCollisionFromMesh(arrayMesh);
    }
    
    private void BuildCollisionFromMesh(ArrayMesh visualMesh)
    {
        if (_collisionShape.Shape != null)
        {
            _collisionShape.Shape.Dispose();
            _collisionShape.Shape = null;
        }

        var shape = visualMesh.CreateTrimeshShape();
        shape.BackfaceCollision = true;
        _collisionShape.Shape   = shape;
        HasCollision = true;
    }
    
    public void BuildCollision()
    {
        if (_meshInstance?.Mesh is not ArrayMesh mesh) return;
        if (mesh.GetSurfaceCount() == 0) return;
        if (_collisionShape == null) return;

        BuildCollisionFromMesh(mesh);
        HasCollision = true;
    }
    
    public void ApplyPrecalculatedMesh(ChunkDataContainer meshArrays, bool buildCollision = true)
    {
        if (meshArrays.Vertices == null || meshArrays.Vertices.Length == 0)
        {
            if (_meshInstance != null) _meshInstance.Mesh = null;
            HasMesh = false;
            return;
        }
        HasMesh = true;

        var godotArrays = new Godot.Collections.Array();
        godotArrays.Resize((int)Mesh.ArrayType.Max);

        godotArrays[(int)Mesh.ArrayType.Vertex] = meshArrays.Vertices;
        godotArrays[(int)Mesh.ArrayType.Index]  = meshArrays.Indices;
        godotArrays[(int)Mesh.ArrayType.Normal] = meshArrays.Normals;
        godotArrays[(int)Mesh.ArrayType.TexUV]  = meshArrays.UVs;
        godotArrays[(int)Mesh.ArrayType.TexUV2] = meshArrays.UV2s;
        godotArrays[(int)Mesh.ArrayType.Color]  = meshArrays.Colors;

        // Reuse existing ArrayMesh instead of allocating a new one
        var arrayMesh = _meshInstance.Mesh as ArrayMesh ?? new ArrayMesh();
        arrayMesh.ClearSurfaces();
        arrayMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, godotArrays);

        _meshInstance.Mesh = arrayMesh;

        if (arrayMesh.GetSurfaceCount() > 0)
            _meshInstance.SetSurfaceOverrideMaterial(0, Main.Instance.CurrentWorld.ChunkManager.Mat);

        if (buildCollision)
            BuildCollisionFromMesh(arrayMesh);
    }
}