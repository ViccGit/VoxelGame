using System;
using System.Collections.Generic;
using Godot;
using VoxelGame.blocks;

public partial class BreakingBlock : Node3D
{
    private MeshInstance3D        _mesh;
    private ShaderMaterial        _mat;
    private StaticBody3D          _tempCollision;
    private static Texture2DArray _destroyStages;

    private Block _block;
    private float _progress;
    private float _hardness;
    private float _idleTimer;
    private float _wobbleVelocity;
    private float _wobbleDisplacement;
    
    public ChunkData ChunkData;
    private const float IdleResetTime = 60f;

    public Vector3I BlockPos  { get; private set; }
    public bool     IsExpired;
    public float    Progress  => _progress;

    public static BreakingBlock Create(Vector3I pos, Block block)
    {
        var node      = new BreakingBlock();
        node.BlockPos = pos;
        node._block   = block;
        node._hardness = block.BlockProperties?.Hardness ?? 1f;

        node.ChunkData = Main.Instance.CurrentWorld.ChunkManager.GetChunkFromVoxelPos(pos).ChunkData;
        
        return node;
    }

    public override void _Ready()
    {
        LoadDestroyStages();

        var shader = GD.Load<Shader>("res://shaders/chunk_coloring.gdshader");
        _mat = new ShaderMaterial { Shader = shader };
        _mat.SetShaderParameter("destroy_stages", _destroyStages);
        _mat.SetShaderParameter("texture_array",  GameRegistry.Instance.BlockRegistry.TextureArray);
        _mat.SetShaderParameter("progress",       0f);

        _mesh = new MeshInstance3D { MaterialOverride = _mat };
        AddChild(_mesh);

        // Center pivot so wobble rotates around block center
        GlobalPosition = (Vector3)BlockPos + new Vector3(0.5f, 0.5f, 0.5f);

        Main.Instance.CurrentWorld.ChunkManager.SetBlockHidden(BlockPos, true);

        RebuildMesh();
        BuildTempCollision();
    }

    public override void _ExitTree()
    {
        Main.Instance.CurrentWorld.ChunkManager.SetBlockHidden(BlockPos, false);
        if (_tempCollision != null) 
            _tempCollision?.QueueFree();
    }

    public override void _Process(double delta)
    {

        if (!Main.Instance.CurrentWorld.ChunkManager.IsBlockHidden(BlockPos))
        {
            IsExpired = true;
        }
        else
        {
            IsExpired = _idleTimer >= IdleResetTime;
        }

        _idleTimer += (float)delta;
        
        if (_idleTimer > 0.1f)
        {
            if (_progress <= 0)
            {
                Main.Instance.CurrentWorld.ChunkManager.SetBlockHidden(BlockPos, false);
                //Main.Instance.CurrentWorld.BlockBreakerManager.Remove(BlockPos);
            }
            _progress -= (float)delta;
        }
        
        _mat.SetShaderParameter("progress", _progress);
        
        float springStiffness = 500f;
        float damping         = 10f;

        _wobbleVelocity     -= _wobbleDisplacement * springStiffness * (float)delta;
        _wobbleVelocity     -= _wobbleVelocity     * damping         * (float)delta;
        _wobbleDisplacement += _wobbleVelocity                       * (float)delta;
        
        if (Mathf.Abs(_wobbleDisplacement) < 0.001f && Mathf.Abs(_wobbleVelocity) < 0.001f)
        {
            Rotation = Vector3.Zero;
            Scale    = Vector3.One;
        }
        else
        {
            float t   = (float)Time.GetTicksMsec() * 0.001f;
            float max = Mathf.DegToRad(12f) * 3f;

            Rotation = new Vector3(
                Mathf.Sin(t * 7.3f)  * _wobbleDisplacement * max * _progress,
                Mathf.Sin(t * 5.7f)  * _wobbleDisplacement * max * _progress,
                Mathf.Sin(t * 9.1f)  * _wobbleDisplacement * max * _progress
            );
        }

        Scale = Vector3.One;
    }

    private float _impulseCooldown;

    public bool Hit(float delta)
    {
        float speed = 1f / Mathf.Max(_hardness, 0.01f);
        _progress   = Mathf.Min(_progress + speed * delta, 1f);
        _idleTimer  = 0f;
        _impulseCooldown -= delta;

        if (_impulseCooldown <= 0f)
        {
            _impulseCooldown = 0.3f;
            _wobbleVelocity  = 15f;
        }

        return _progress >= 1f;
    }

    // -------------------------------------------------------------------------
    // Mesh
    // -------------------------------------------------------------------------

    private void RebuildMesh()
    {
        var center  = new Vector3(0.5f, 0.5f, 0.5f);
        var verts   = new List<Vector3>();
        var uvs     = new List<Vector2>();
        var uv2s    = new List<Vector2>();
        var normals = new List<Vector3>();
        var colors  = new List<Color>();
        var indices = new List<int>();

        var bakedFaces = _block.BlockProperties?.Model?.BakedFaces;
        string[] faceNames = { "up", "down", "north", "south", "east", "west" };

        foreach (var box in _block.CollisionBoxes)
        {
            var from = box.FromVec / 16f;
            var to   = box.ToVec   / 16f;

            foreach (var faceName in faceNames)
            {
                int layer = 0;
                if (bakedFaces?.TryGetValue(faceName, out var ql) == true && ql.Count > 0)
                    layer = (int)ql[0].TextureLayer.X;

                var (a, b, c, d, normal) = FaceGeometry(faceName, from, to);
                var layerVec             = new Vector2(layer, 0);

                // --- 1. SETUP U AND V AXES FOR INTERPOLATION ---
                Vector3 U = Vector3.Zero;
                Vector3 V = Vector3.Zero;

                if (faceName == "up" || faceName == "down") {
                    U = Vector3.Right; // +X
                    V = Vector3.Back;  // +Z
                } else if (faceName == "east" || faceName == "west") {
                    U = Vector3.Up;    // +Y
                    V = Vector3.Back;  // +Z
                } else { // "north" or "south"
                    U = Vector3.Right; // +X
                    V = Vector3.Up;    // +Y
                }

                Vector3I iU = new Vector3I((int)U.X, (int)U.Y, (int)U.Z);
                Vector3I iV = new Vector3I((int)V.X, (int)V.Y, (int)V.Z);
                Vector3I iNormal = new Vector3I((int)normal.X, (int)normal.Y, (int)normal.Z);
                Vector3I neighborPos = BlockPos + iNormal;

                // --- 2. CALCULATE FULL-BLOCK CORNER AO ---
                float ao00 = GreedyMeshing.CalculateGlobalAO(Main.Instance.CurrentWorld.ChunkManager, neighborPos, -iU, -iV, -iU - iV);
                float ao10 = GreedyMeshing.CalculateGlobalAO(Main.Instance.CurrentWorld.ChunkManager, neighborPos,  iU, -iV,  iU - iV);
                float ao01 = GreedyMeshing.CalculateGlobalAO(Main.Instance.CurrentWorld.ChunkManager, neighborPos, -iU,  iV, -iU + iV);
                float ao11 = GreedyMeshing.CalculateGlobalAO(Main.Instance.CurrentWorld.ChunkManager, neighborPos,  iU,  iV,  iU + iV);
                // --- 3. INTERPOLATE AO FOR EACH LOCAL VERTEX ---
                float GetVertexAO(Vector3 vertex)
                {
                    // Get the range of this face along U and V axes
                    float uMin = Mathf.Min(from.Dot(U), to.Dot(U));
                    float uMax = Mathf.Max(from.Dot(U), to.Dot(U));
                    float vMin = Mathf.Min(from.Dot(V), to.Dot(V));
                    float vMax = Mathf.Max(from.Dot(V), to.Dot(V));

                    float uRange = uMax - uMin;
                    float vRange = vMax - vMin;

                    float uVal = uRange > 0f ? (vertex.Dot(U) - uMin) / uRange : 0f;
                    float vVal = vRange > 0f ? (vertex.Dot(V) - vMin) / vRange : 0f;

                    uVal = Mathf.Clamp(uVal, 0f, 1f);
                    vVal = Mathf.Clamp(vVal, 0f, 1f);

                    return ao00 * (1f - uVal) * (1f - vVal) +
                           ao10 * uVal * (1f - vVal) +
                           ao01 * (1f - uVal) * vVal +
                           ao11 * uVal * vVal;
                }

                float aoA = GetVertexAO(a);
                float aoB = GetVertexAO(b);
                float aoC = GetVertexAO(c);
                float aoD = GetVertexAO(d);

                // --- 4. BUILD MESH DATA ---
                int start = verts.Count;
                verts.AddRange(new[]  { a - center, b - center, c - center, d - center });
                normals.AddRange(new[]{ normal, normal, normal, normal });
                uvs.AddRange(new[]
                {
                    new Vector2(0,0), new Vector2(1,0),
                    new Vector2(1,1), new Vector2(0,1)
                });
                uv2s.AddRange(new[]   { layerVec, layerVec, layerVec, layerVec });
                
                colors.AddRange(new[] {

                    new Color(aoA, aoA, aoA),

                    new Color(aoB, aoB, aoB),

                    new Color(aoC, aoC, aoC),

                    new Color(aoD, aoD, aoD)

                });
                
                indices.AddRange(new[]{ start, start+1, start+2, start, start+2, start+3 });
            }
        }
        
        if (verts.Count == 0) return;
        
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]  = uvs.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = uv2s.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color]  = colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index]  = indices.ToArray();

        var am = new ArrayMesh();
        am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        _mesh.Mesh = am;
    }

    // Correct outward-facing winding per face matching Godot's coord system
    private static (Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        FaceGeometry(string face, Vector3 from, Vector3 to) => face switch
    {
        "up"    => (new(from.X, to.Y,   from.Z), new(to.X,   to.Y,   from.Z),
                    new(to.X,   to.Y,   to.Z),   new(from.X, to.Y,   to.Z),   Vector3.Up),
        "down"  => (new(from.X, from.Y, to.Z),   new(to.X,   from.Y, to.Z),
                    new(to.X,   from.Y, from.Z), new(from.X, from.Y, from.Z), Vector3.Down),
        "north" => (new(to.X,   to.Y,   from.Z), new(from.X, to.Y,   from.Z),
                    new(from.X, from.Y, from.Z), new(to.X,   from.Y, from.Z), Vector3.Forward),
        "south" => (new(from.X, to.Y,   to.Z),   new(to.X,   to.Y,   to.Z),
                    new(to.X,   from.Y, to.Z),   new(from.X, from.Y, to.Z),   Vector3.Back),
        "east"  => (new(to.X,   to.Y,   to.Z),   new(to.X,   to.Y,   from.Z),
                    new(to.X,   from.Y, from.Z), new(to.X,   from.Y, to.Z),   Vector3.Right),
        "west"  => (new(from.X, to.Y,   from.Z), new(from.X, to.Y,   to.Z),
                    new(from.X, from.Y, to.Z),   new(from.X, from.Y, from.Z), Vector3.Left),
        _       => (Vector3.Zero, Vector3.Zero, Vector3.Zero, Vector3.Zero, Vector3.Zero)
    };

    // -------------------------------------------------------------------------
    // Collision
    // -------------------------------------------------------------------------

    private void BuildTempCollision()
    {
        var body = new StaticBody3D();

        foreach (var box in _block.CollisionBoxes)
        {
            var shape    = new CollisionShape3D();
            shape.Shape  = new BoxShape3D { Size = (box.ToVec - box.FromVec) / 16f };
            shape.Position = (box.FromVec + box.ToVec) / 2f / 16f;
            body.AddChild(shape);
        }

        Main.Instance.CurrentWorld.AddChild(body);
        body.GlobalPosition = (Vector3)BlockPos;
        _tempCollision = body;
    }

    // -------------------------------------------------------------------------
    // Destroy stages
    // -------------------------------------------------------------------------

    private static void LoadDestroyStages()
    {
        if (_destroyStages != null) return;

        var images = new Godot.Collections.Array<Image>();
        for (int i = 0; i < 10; i++)
        {
            var tex = GD.Load<Texture2D>($"res://assets/core/textures/block/destroy_stage_{i}.png");
            if (tex == null) { GD.PrintErr($"[BreakingBlock] Missing destroy_stage_{i}.png"); continue; }
            var img = tex.GetImage();
            img.Convert(Image.Format.Rgba8);
            images.Add(img);
        }

        _destroyStages = new Texture2DArray();
        _destroyStages.CreateFromImages(images);
    }
}