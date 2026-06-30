using System.Collections.Generic;
using Godot;

[GlobalClass]
public partial class PlayerManager : Node
{
    private readonly PackedScene _playerScene =
        GD.Load<PackedScene>("res://entity/player.tscn");

    private readonly Dictionary<int, Player> _players = new();

    public override void _Ready()
    {
        NetworkManager.Instance.PlayerConnected    += OnPlayerConnected;
        NetworkManager.Instance.PlayerDisconnected += OnPlayerDisconnected;
    }

    private void OnPlayerConnected(int peerId)
    {
        if (!NetworkManager.Instance.IsHost) return;
        Rpc(MethodName.SpawnPlayer, peerId);
    }

    private void OnPlayerDisconnected(int peerId)
    {
        if (!NetworkManager.Instance.IsHost) return;
        Rpc(MethodName.DespawnPlayer, peerId);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void SpawnPlayer(int peerId = 1)
    {
        Input.MouseMode = Input.MouseModeEnum.Captured;
        var player = _playerScene.Instantiate<Player>();
        player.Name = peerId.ToString();
        player.SetMultiplayerAuthority(peerId);

        AddChild(player);
        var spawnPos = Main.Instance.CurrentWorld.Terrain.GetSpawnPosition();
        player.GlobalPosition = spawnPos with { Y = spawnPos.Y + 2f };

        _players[peerId] = player;
        GD.Print($"[PlayerManager] Spawned player {peerId}");
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true,
        TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)] 
    public void DespawnPlayer(int peerId)
    {
        if (!_players.TryGetValue(peerId, out var player)) return;
        _players.Remove(peerId);
        player.QueueFree();
        GD.Print($"[PlayerManager] Despawned player {peerId}");
    }

    public Player GetPlayer(int peerId) =>
        _players.GetValueOrDefault(peerId);
}