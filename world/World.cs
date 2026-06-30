using Godot;
using VoxelGame.blocks;

namespace VoxelGame;

public partial class World : Node3D
{
    public Terrain Terrain;
    public BlockBreakerManager BlockBreakerManager;
    public ChunkManager ChunkManager;
    public PlayerManager PlayerManager { get; set; }
    public NetworkManager NetworkManager { get; set; }
    private bool _generationComplete = false;
    
    public float TimeOfDay = 0.4f;
    public float DayDurationSeconds { get; set; } = 60f; // 10 min day

    public override void _Ready()
    {
        Terrain      = GetNode<Terrain>("Terrain");
        ChunkManager = GetNode<ChunkManager>("Terrain/ChunkManager");
        
        BlockBreakerManager = new BlockBreakerManager();
        NetworkManager = new NetworkManager();
        PlayerManager = new PlayerManager();
        
        AddChild(BlockBreakerManager);
        AddChild(NetworkManager);
        AddChild(PlayerManager);
        
        var args    = OS.GetCmdlineArgs();
        int joinIdx = System.Array.IndexOf(args, "--join");

        if (joinIdx != -1 && joinIdx + 1 < args.Length)
            NetworkManager.Join(args[joinIdx + 1]); // joining someone else
        else
            NetworkManager.Host();                  // host always — solo or server

        Terrain.GenerationComplete += OnGenerationComplete;
        Terrain.StartGeneration();
    }
    
     
    private void StartServer()
    {
        GD.Print("[Main] Starting as server");
        NetworkManager.Host();
        Terrain.GenerationComplete += OnGenerationComplete;
        Terrain.StartGeneration();
    }
    
    private void StartClient(string address)
    {
        GD.Print("[Main] Starting as client");
        NetworkManager.Join(address);
        Terrain.GenerationComplete += OnGenerationComplete;
        Terrain.StartGeneration();
    }
    
    
    public override void _Process(double delta)
    {
        TimeOfDay = (TimeOfDay + (float)delta / DayDurationSeconds) % 1f;

        if (!_generationComplete) return;
        if (!NetworkManager.IsConnected) return;
        
        if (!ChunkManager.AreChunksMeshed(Terrain.InitialChunkPositions)) return;

        if (NetworkManager.IsHost)
            PlayerManager.Rpc(PlayerManager.MethodName.SpawnPlayer, NetworkManager.LocalId);

        ChunkManager.UpdateCachedPlayerChunk(ChunkManager.VoxelToChunkPosition(GetLocalPlayer().BlockPosition()));
        ChunkManager.PromoteNearbyCollision(ChunkManager.VoxelToChunkPosition(GetLocalPlayer().BlockPosition()));
        
        var chunkLoader = new ChunkLoader();
        ChunkManager.ChunkLoader = chunkLoader;
        ChunkManager.AddChild(chunkLoader);
        
        _generationComplete = false;
    }

    private void OnGenerationComplete()
    {
        GD.Print("[Main] Generation signal received — waiting for mesh flush");
        _generationComplete = true;
    }
    
    public Player GetLocalPlayer() =>
        PlayerManager.GetPlayer(NetworkManager.LocalId);
    
    //
    // World Funcs
    //
    
    public void PlayerPlaceVoxel(Vector3I pos, Block block)
    {
        
        if (!NetworkManager.IsHost) return;
        
        var blockId = GameRegistry.Instance.BlockRegistry.GetNumericalId(block);
        if (block == null) return;
        
        Rpc(MethodName.RPCPlayerPlaceVoxel, pos, blockId);
    }
    
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RPCPlayerPlaceVoxel(Vector3I pos, int blockId)
    {
        // Only host validates and broadcasts
        if (!NetworkManager.IsHost) return;

        // Validate distance
        int senderId = Multiplayer.GetRemoteSenderId();
        var player   = PlayerManager.GetPlayer(senderId);
        if (player != null && player.GlobalPosition.DistanceTo((Vector3)pos) > 10f) return;

        // Broadcast to all peers including self
        Rpc(MethodName.ConfirmAddVoxel, pos, blockId);
    }
    
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ConfirmAddVoxel(Vector3I pos, int blockId)
    {
        var block = GameRegistry.Instance.BlockRegistry.GetBlockById(blockId);
        if (block == null) return;
        if (block == Blocks.Air) 
            Main.Instance.CurrentWorld.ChunkManager.RemoveVoxel(pos);
        else 
            Main.Instance.CurrentWorld.ChunkManager.AddVoxel(pos, block);
    }
    
    public void PlayerSetBreakProgress(Vector3I pos, float progress)
    {
        if (!NetworkManager.IsHost) return;

        Rpc(MethodName.RPCPlayerSetBreakProgress, pos, progress);
    }
    
    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RPCPlayerSetBreakProgress(Vector3I pos, float progress)
    {
        if (!NetworkManager.IsHost) return;

        int senderId = Multiplayer.GetRemoteSenderId();
        var player   = PlayerManager.GetPlayer(senderId);
        if (player != null && player.GlobalPosition.DistanceTo((Vector3)pos) > 10f) return;

        var block = ChunkManager.GetVoxel(pos);
        if (block == Blocks.Air) return;
        Main.Instance.CurrentWorld.ChunkManager.SetBreakProgress(pos, progress);
    }
}