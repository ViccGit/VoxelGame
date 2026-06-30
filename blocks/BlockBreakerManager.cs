using Godot;
using System.Collections.Generic;
using VoxelGame.blocks;

public partial class BlockBreakerManager : Node
{

    private readonly Dictionary<Vector3I, BreakingBlock> _active = new();
    public override void _Process(double delta)
    {
        var expired = new List<Vector3I>();
        foreach (var (pos, node) in _active)
            if (node.IsExpired) expired.Add(pos);

        foreach (var pos in expired)
            Remove(pos);
    }

    // Returns true if block is fully broken
    public bool Hit(Vector3I pos, Block block, float delta)
    {
        if (!_active.TryGetValue(pos, out var node))
        {
            node = BreakingBlock.Create(pos, block);
            AddChild(node);
            _active[pos] = node;
        }

        if (node.Hit(delta))
        {
            Remove(pos);
            return true;
        }

        return false;
    }

    public void StopHitting(Vector3I pos)
    {
        // Leave it — idle timer in BreakingBlock handles reset
    }

    public void Remove(Vector3I pos)
    {
        if (_active.TryGetValue(pos, out var node))
        {
            node.QueueFree();
            _active.Remove(pos);
        }
    }

    public float GetProgress(Vector3I pos) =>
        _active.TryGetValue(pos, out var node) ? node.Progress : 0f;
}