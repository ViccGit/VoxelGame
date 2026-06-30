using Godot;

public partial class CloudLayer : MultiMeshInstance3D
{
    public Node3D TrackedNode;
    public int GridSize = 256;
    public float CellSize = 8f;
    public float CloudHeight = 120f;
    public float CloudThickness = 4f;
    public float Density = 0.5f;
    public float ScrollSpeed = 4f;
    public Color Tint = Colors.White;
    
    public int MaxRebuildRowsPerFrame = 8;

    private FastNoiseLite _noise;
    private float _windOffset = 0f;
    private Vector2I _lastGridCenter = new Vector2I(-999999, -999999);
    
    // NEW: Tracks the grid center of the mesh currently being rendered
    private Vector2I _activeGridCenter = new Vector2I(-999999, -999999);
    private const float WindOffsetRewrapThreshold = 100000f;
    
    private Transform3D[] _transforms;
    private StandardMaterial3D _material;
    
    private bool _rebuildInProgress = false;
    private Vector2I _rebuildGridCenter;
    private int _rebuildRow;
    private int _rebuildActiveCount;

    public override void _Ready()
    {
        if (DisplayServer.GetName() == "headless" || OS.HasFeature("dedicated_server"))
        {
            QueueFree();
            return;
        }

        _material = new StandardMaterial3D
        {
            AlbedoColor = Tint,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Disabled,
            CullMode = BaseMaterial3D.CullModeEnum.Back,
            DisableFog = true
        };

        var boxMesh = new BoxMesh
        {
            Size = new Vector3(CellSize, CloudThickness, CellSize),
            Material = _material
        };

        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        _noise = new FastNoiseLite();
        _noise.Seed = 12345;
        _noise.NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex;
        _noise.Frequency = 0.03f;

        Multimesh = new MultiMesh
        {
            Mesh = boxMesh,
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            InstanceCount = GridSize * GridSize
        };

        _transforms = new Transform3D[GridSize * GridSize];
        TopLevel = true;

        float spread = GridSize * CellSize;
        CustomAabb = new Aabb(
            new Vector3(-spread / 2f, -CloudThickness, -spread / 2f), 
            new Vector3(spread, CloudThickness * 2f, spread)          
        );
    }

    public void UpdateTint()
    {
        if (_material != null)
        {
            _material.AlbedoColor = Tint;
        }
    }

    public override void _Process(double delta)
    {
        if (TrackedNode == null)
        {
            var world = Main.Instance?.CurrentWorld;
            if (world == null) return;
            
            var playerManager = world.PlayerManager;
            if (playerManager == null) return;
            var localPlayer = playerManager.GetPlayer(world.NetworkManager.LocalId);
            if (localPlayer == null) return;
            
            TrackedNode = localPlayer;
            GD.Print("[CloudLayer]: Player found! Spawning clouds."); 
        }

        _windOffset += ScrollSpeed * (float)delta;

        float playerX = TrackedNode.GlobalPosition.X;
        float playerZ = TrackedNode.GlobalPosition.Z;

        int centerCellX = Mathf.FloorToInt(playerX / CellSize);
        int centerCellZ = Mathf.FloorToInt(playerZ / CellSize);
        
        int windCellX = Mathf.FloorToInt(_windOffset / CellSize);

        Vector2I currentGridCenter = new Vector2I(centerCellX - windCellX, centerCellZ);
        
        // Initialize active anchors on the very first frame
        if (_activeGridCenter.X == -999999)
        {
            _activeGridCenter = currentGridCenter;
            _lastGridCenter = currentGridCenter;
        }

        if (currentGridCenter != _lastGridCenter && !_rebuildInProgress)
        {
            StartRebuild(currentGridCenter);
            _lastGridCenter = currentGridCenter;
        }

        if (_rebuildInProgress)
            ContinueRebuild();

        // FIX: Drive the global positioning using the active mesh coordinate space 
        // combined with a continuous wind offset. No more snapping or fractional jumps!
        GlobalPosition = new Vector3(
            (_activeGridCenter.X * CellSize) + _windOffset,
            CloudHeight,
            _activeGridCenter.Y * CellSize
        );
    }

    private void StartRebuild(Vector2I gridCenter)
    {
        _rebuildGridCenter = gridCenter;
        _rebuildRow = -GridSize / 2;
        _rebuildActiveCount = 0;
        _rebuildInProgress = true;
    }

    private void ContinueRebuild()
    {
        int halfGrid = GridSize / 2;
        int rowsThisFrame = 0;

        while (_rebuildRow < halfGrid && rowsThisFrame < MaxRebuildRowsPerFrame)
        {
            int x = _rebuildRow;
            int logicalX = _rebuildGridCenter.X + x;

            for (int z = -halfGrid; z < halfGrid; z++)
            {
                int logicalZ = _rebuildGridCenter.Y + z;
                float noiseVal = (_noise.GetNoise2D(logicalX, logicalZ) + 1f) / 2f;

                if (noiseVal > (1.0f - Density))
                {
                    var pos = new Vector3(x * CellSize, 0, z * CellSize);
                    _transforms[_rebuildActiveCount] = new Transform3D(Basis.Identity, pos);
                    _rebuildActiveCount++;
                }
            }
            _rebuildRow++;
            rowsThisFrame++;
        }

        if (_rebuildRow >= halfGrid)
        {
            Multimesh.VisibleInstanceCount = _rebuildActiveCount;
            for (int i = 0; i < _rebuildActiveCount; i++)
                Multimesh.SetInstanceTransform(i, _transforms[i]);

            // FIX: Only switch coordinate anchors when the mesh data completely matches!
            _activeGridCenter = _rebuildGridCenter;
            _rebuildInProgress = false;
        }
    }
}