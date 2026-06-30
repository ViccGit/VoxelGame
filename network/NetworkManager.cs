using Godot;

[GlobalClass]
public partial class NetworkManager : Node
{
    public static NetworkManager Instance { get; private set; }

    public const int DefaultPort = 7777;
    public const int MaxPlayers  = 32;

    public int  LocalId     => Multiplayer.GetUniqueId();
    public bool IsHost      => Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer();
    public bool IsConnected => Multiplayer.MultiplayerPeer != null &&
                               Multiplayer.MultiplayerPeer.GetConnectionStatus() ==
                               MultiplayerPeer.ConnectionStatus.Connected;

    [Signal] public delegate void PlayerConnectedEventHandler(int peerId);
    [Signal] public delegate void PlayerDisconnectedEventHandler(int peerId);
    [Signal] public delegate void ConnectionFailedEventHandler();
    [Signal] public delegate void ServerDisconnectedEventHandler();

    public override void _Ready()
    {
        Instance = this;

        Multiplayer.PeerConnected      += OnPeerConnected;
        Multiplayer.PeerDisconnected   += OnPeerDisconnected;
        Multiplayer.ConnectedToServer  += OnConnectedToServer;
        Multiplayer.ConnectionFailed   += OnConnectionFailed;
        Multiplayer.ServerDisconnected += OnServerDisconnected;
    }

    public Error Host(int port = DefaultPort)
    {
        var peer = new ENetMultiplayerPeer();
        var err  = peer.CreateServer(port, MaxPlayers);
        if (err != Error.Ok) { GD.PrintErr($"[NetworkManager] Failed to host: {err}"); return err; }

        Multiplayer.MultiplayerPeer = peer;
        GD.Print($"[NetworkManager] Hosting on port {port}");
        return Error.Ok;
    }

    public Error Join(string address, int port = DefaultPort)
    {
        var peer = new ENetMultiplayerPeer();
        var err  = peer.CreateClient(address, port);
        if (err != Error.Ok) { GD.PrintErr($"[NetworkManager] Failed to join {address}:{port}"); return err; }

        Multiplayer.MultiplayerPeer = peer;
        GD.Print($"[NetworkManager] Joining {address}:{port}");
        return Error.Ok;
    }

    public void Disconnect()
    {
        Multiplayer.MultiplayerPeer?.Close();
        Multiplayer.MultiplayerPeer = null;
    }

    private void OnPeerConnected(long id)    { GD.Print($"[NetworkManager] Peer connected: {id}");    EmitSignal(SignalName.PlayerConnected,    (int)id); }
    private void OnPeerDisconnected(long id) { GD.Print($"[NetworkManager] Peer disconnected: {id}"); EmitSignal(SignalName.PlayerDisconnected, (int)id); }
    private void OnConnectedToServer()       => GD.Print($"[NetworkManager] Connected as {LocalId}");
    private void OnConnectionFailed()        { GD.PrintErr("[NetworkManager] Connection failed");      EmitSignal(SignalName.ConnectionFailed); }
    private void OnServerDisconnected()      { GD.PrintErr("[NetworkManager] Server disconnected");    EmitSignal(SignalName.ServerDisconnected); }
}