using VoxelGame.entities;

public partial class ZombieEntity : Entity
{
    private Entity _target;
    private float  _attackCooldown;

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (IsDead) return;

        _attackCooldown -= (float)delta;

        if (_target == null || !IsInstanceValid(_target))
        {
            _target = FindNearestPlayer();
            return;
        }

        var dir = (_target.GlobalPosition - GlobalPosition).Normalized();
        Move(dir);
        LookToward(_target.GlobalPosition);

        float dist = GlobalPosition.DistanceTo(_target.GlobalPosition);
        if (dist < 1.5f && _attackCooldown <= 0f)
        {
            _target.Damage(3f);
            _attackCooldown = 1f; // 1 attack per second
        }
    }

    private Entity FindNearestPlayer()
    {
        // query your world for nearby players
        return null;
    }
}