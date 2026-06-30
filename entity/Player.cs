using Godot;
using VoxelGame.blocks;
using VoxelGame.entities;
using VoxelGame.util;

public partial class Player : Entity
{
    [Export] public float MouseSensitivity { get; set; } = 0.002f;
    public float JumpVelocity     { get; set; } = 9f;

    [Signal] public delegate void AddVoxelEventHandler(Vector3I pos, Block block);
    [Signal] public delegate void RemoveVoxelEventHandler(Vector3I pos);

    private Node3D         _cameraPivot;
    private Camera3D       _camera;
    private InteractionCast _interactionRay;
    private MeshInstance3D _selectionBox;

    private Vector3I _targetedBlock;
    private bool     _hasTarget;
    public bool blockAtHead;
    private bool              _isBreaking;

    // -------------------------------------------------------------------------
    // Lifecycle
    // -------------------------------------------------------------------------

    public override void _Ready()
    {
        base._Ready();

        _cameraPivot    = GetNode<Node3D>("CameraPivot");
        _camera         = GetNode<Camera3D>("CameraPivot/Camera3D");
        _interactionRay = GetNode<InteractionCast>("CameraPivot/Camera3D/RayCast3D");
        _selectionBox   = GetNode<MeshInstance3D>("SelectionBox");
        _interactionRay.AddException(this);
        
        Setup(Entities.Player);
        _cameraPivot.SetPosition(new Vector3(0,((BoxShape3D)_collision.GetShape()).Size.Y/2*0.8f,0));

        SetupSelectionBox();
    }
    
    public override void _Process(double delta)
    {
        base._Process(delta);
        if (IsMultiplayerAuthority())
            Hud.Instance.SetDebugText(GetPosition().ToString());
    }

    // -------------------------------------------------------------------------
    // Input
    // -------------------------------------------------------------------------

    public override void _UnhandledInput(InputEvent @event)
    {
        
        if (!IsMultiplayerAuthority()) 
            return;
        
        if (@event is InputEventMouseMotion motion)
        {
            RotateY(-motion.Relative.X * MouseSensitivity);
            _cameraPivot.RotateX(-motion.Relative.Y * MouseSensitivity);
            _cameraPivot.Rotation = _cameraPivot.Rotation with
            {
                X = Mathf.Clamp(_cameraPivot.Rotation.X,
                    Mathf.DegToRad(-89f),
                    Mathf.DegToRad(89f))
            };
        }

        if (@event.IsActionPressed("ui_cancel"))
            Input.MouseMode = Input.MouseModeEnum.Visible;

        if (@event.IsActionPressed("add_block") && _hasTarget)
        {
            var hit = _interactionRay.GetRayHit();
            if (hit != null && hit.AddPosition != BlockPosition() && hit.AddPosition != HeadBlockPos())
                Main.Instance.CurrentWorld.PlayerPlaceVoxel(blockAtHead ? _targetedBlock : hit.AddPosition, Blocks.Test);
        }
        
    }
    
    //
    //
    //

    public Vector3I HeadBlockPos()
    {
        Vector3 headPos = _interactionRay.GlobalPosition;
        return new Vector3I(
            Mathf.FloorToInt(headPos.X),
            Mathf.FloorToInt(headPos.Y),
            Mathf.FloorToInt(headPos.Z)
        );
    }

    // -------------------------------------------------------------------------
    // Physics
    // -------------------------------------------------------------------------

    public override void _PhysicsProcess(double delta)
    {
        if (!IsMultiplayerAuthority()) return;
        
        base._PhysicsProcess(delta);

        if (Input.IsActionJustPressed("move_up"))
            Jump(JumpVelocity);

        var inputDir = Input.GetVector("move_left", "move_right", "move_forward", "move_backward");
        var direction = (Transform.Basis * new Vector3(inputDir.X, 0, inputDir.Y)).Normalized();

        if (direction.LengthSquared() > 0f)
        {
            Velocity = Velocity with { X = direction.X * MoveSpeed, Z = direction.Z * MoveSpeed };
        }
        else
        {
            Velocity = Velocity with
            {
                X = Mathf.MoveToward(Velocity.X, 0f, MoveSpeed),
                Z = Mathf.MoveToward(Velocity.Z, 0f, MoveSpeed)
            };
        }

        UpdateSelection();
        
        _isBreaking = Input.IsActionPressed("remove_block") && _hasTarget;
        
        if (_isBreaking)
        {
            var block = Main.Instance.CurrentWorld.ChunkManager.GetVoxel(_targetedBlock);
            if (block != null)
            {
                bool broken = Main.Instance.CurrentWorld.BlockBreakerManager.Hit(_targetedBlock, block, (float)delta);
                if (broken)
                    Main.Instance.CurrentWorld.PlayerPlaceVoxel(_targetedBlock, Blocks.Air);
            }
        }
        else if (_hasTarget)
        {
            Main.Instance.CurrentWorld.BlockBreakerManager.StopHitting(_targetedBlock);
        }
        
        if (Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.SyncTransform, GlobalPosition, GlobalRotation, Velocity);
    }
    
    // -------------------------------------------------------------------------
    // Network
    // -------------------------------------------------------------------------
    
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void SyncTransform(Vector3 pos, Vector3 rot, Vector3 vel)
    {
        // Only accept from the authority
        if (Multiplayer.GetRemoteSenderId() != GetMultiplayerAuthority()) return;

        GlobalPosition = pos;
        GlobalRotation = rot;
        Velocity       = vel;
    }
    
    // -------------------------------------------------------------------------
    // World
    // -------------------------------------------------------------------------
    
    // -------------------------------------------------------------------------
    // Selection box
    // -------------------------------------------------------------------------

    private void SetupSelectionBox()
    {
        var mat = new StandardMaterial3D
        {
            ShadingMode     = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor     = Colors.Black,
            CullMode        = BaseMaterial3D.CullModeEnum.Disabled,
            DepthDrawMode   = BaseMaterial3D.DepthDrawModeEnum.Disabled,
            NoDepthTest     = true,
            RenderPriority  = 2
        };
        _selectionBox.MaterialOverride = mat;
        _selectionBox.Hide();
    }

    private void UpdateSelection()
    {

        var blockHead = _chunkManager.GetVoxel(HeadBlockPos());
        blockAtHead = blockHead != null && blockHead.BlockProperties.HasCollision;

        if (blockAtHead)
        {
            _targetedBlock = HeadBlockPos();
            _hasTarget = true;
            DrawSelectionFromDefinition(blockHead, _targetedBlock);
            _selectionBox.Show();
            return;
        }

        _interactionRay.ForceRaycastUpdate();

        if (!_interactionRay.IsColliding())
        {
            _selectionBox.Hide();
            _hasTarget = false;
            return;
        }

        var hitPos = _interactionRay.GetCollisionPoint();
        var hitNormal = _interactionRay.GetCollisionNormal();

        _targetedBlock = new Vector3I(
            Mathf.FloorToInt(hitPos.X - hitNormal.X * 0.5f),
            Mathf.FloorToInt(hitPos.Y - hitNormal.Y * 0.5f),
            Mathf.FloorToInt(hitPos.Z - hitNormal.Z * 0.5f)
        );
        _hasTarget = true;

        var gridPos = _chunkManager.VoxelToChunkPosition(_targetedBlock);
        var local = _chunkManager.GlobalToLocal(_targetedBlock);
        var chunk = _chunkManager.GetChunkFromGridPos(gridPos);

        var block = chunk?.ChunkData.GetBlock(local.X, local.Y, local.Z);
        if (block != null)
        {
            DrawSelectionFromDefinition(block, _targetedBlock);
        }

        _selectionBox.Show();
    }

    private void DrawSelectionFromDefinition(Block block, Vector3I blockPos) {
        var mesh = new ImmediateMesh();
        _selectionBox.Mesh           = mesh;
        _selectionBox.GlobalPosition = (Vector3)blockPos;
        _selectionBox.GlobalRotation = Vector3.Zero;

        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);

        foreach (var box in block.CollisionBoxes)
        {
            const float expand = 0.001f; // just barely off the surface
            var from = box.FromVec / 16f - new Vector3(expand, expand, expand);
            var to   = box.ToVec   / 16f + new Vector3(expand, expand, expand);
            DrawFaceOverlays(mesh, from, to);
        }

        mesh.SurfaceEnd();
    }

    private void DrawFaceOverlays(ImmediateMesh mesh, Vector3 from, Vector3 to)
    {
        // Each face drawn as a quad directly on the block surface
        // Up
        DrawFaceQuad(mesh,
            new Vector3(from.X, to.Y, from.Z),
            new Vector3(to.X,   to.Y, from.Z),
            new Vector3(to.X,   to.Y, to.Z),
            new Vector3(from.X, to.Y, to.Z));

        // Down
        DrawFaceQuad(mesh,
            new Vector3(from.X, from.Y, to.Z),
            new Vector3(to.X,   from.Y, to.Z),
            new Vector3(to.X,   from.Y, from.Z),
            new Vector3(from.X, from.Y, from.Z));

        // North
        DrawFaceQuad(mesh,
            new Vector3(to.X,   to.Y,   from.Z),
            new Vector3(from.X, to.Y,   from.Z),
            new Vector3(from.X, from.Y, from.Z),
            new Vector3(to.X,   from.Y, from.Z));

        // South
        DrawFaceQuad(mesh,
            new Vector3(from.X, to.Y,   to.Z),
            new Vector3(to.X,   to.Y,   to.Z),
            new Vector3(to.X,   from.Y, to.Z),
            new Vector3(from.X, from.Y, to.Z));

        // East
        DrawFaceQuad(mesh,
            new Vector3(to.X, to.Y,   from.Z),
            new Vector3(to.X, to.Y,   to.Z),
            new Vector3(to.X, from.Y, to.Z),
            new Vector3(to.X, from.Y, from.Z));

        // West
        DrawFaceQuad(mesh,
            new Vector3(from.X, to.Y,   to.Z),
            new Vector3(from.X, to.Y,   from.Z),
            new Vector3(from.X, from.Y, from.Z),
            new Vector3(from.X, from.Y, to.Z));
    }

    // Draws a quad as a wire grid using ImmediateMesh lines-as-triangles trick
    private void DrawFaceQuad(ImmediateMesh mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        const float lineWidth = 0.008f;
        DrawWireEdge(mesh, a, b, lineWidth);
        DrawWireEdge(mesh, b, c, lineWidth);
        DrawWireEdge(mesh, c, d, lineWidth);
        DrawWireEdge(mesh, d, a, lineWidth);
    }

    private void DrawWireEdge(ImmediateMesh mesh, Vector3 a, Vector3 b, float width)
    {
        var dir = (b - a).Normalized();
        var up = Mathf.Abs(dir.Dot(Vector3.Up)) > 0.9f ? Vector3.Forward : Vector3.Up;
        var perp = dir.Cross(up).Normalized() * width * 0.5f;

        // Quad along the edge
        mesh.SurfaceAddVertex(a - perp);
        mesh.SurfaceAddVertex(a + perp);
        mesh.SurfaceAddVertex(b + perp);
        mesh.SurfaceAddVertex(a - perp);
        mesh.SurfaceAddVertex(b + perp);
        mesh.SurfaceAddVertex(b - perp);
    }
}