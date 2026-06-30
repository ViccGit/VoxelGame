using Godot;
using VoxelGame.entities;
using VoxelGame.util;

namespace VoxelGame.entities;

public partial class Entity : CharacterBody3D
{
    // -------------------------------------------------------------------------
    // Signals
    // -------------------------------------------------------------------------

    [Signal] public delegate void DiedEventHandler(Entity entity);
    [Signal] public delegate void DamagedEventHandler(Entity entity, float amount);

    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    public EntityDefinition Definition { get; private set; }

    public float MaxHealth  { get; private set; }
    public float Health     { get; private set; }
    public float MoveSpeed  { get; private set; }
    public bool  IsHostile  { get; private set; }
    public bool  IsDead     => Health <= 0f;

    public float NetHeadYaw   { get; private set; }
    public float HeadPitch    { get; private set; }
    
    public bool IsInsideBlock { get; private set; }

    // -------------------------------------------------------------------------
    // Internal
    // -------------------------------------------------------------------------

    private EntityAnimator  _animator;
    public CollisionShape3D _collision;
    private float            _ageInTicks;
    public ChunkManager   _chunkManager;


    // -------------------------------------------------------------------------
    // Setup
    // -------------------------------------------------------------------------

    public override void _Ready()
    {
        _collision = GetNode<CollisionShape3D>("CollisionShape3D");
        _chunkManager = Main.Instance.CurrentWorld.ChunkManager;
    }

    public void Setup(EntityDefinition def)
    {
        Definition = def;
        MaxHealth  = def.MaxHealth;
        Health     = def.MaxHealth;
        MoveSpeed  = def.MoveSpeed;
        IsHostile  = def.IsHostile;

        _collision.Shape = new BoxShape3D { Size = def.CollisionSize };
    }

    public void AttachAnimator(EntityAnimator animator)
    {
        _animator = animator;
    }

    // -------------------------------------------------------------------------
    // Lifecycle
    // -------------------------------------------------------------------------

    public override void _Process(double delta)
    {
        _ageInTicks += (float)delta * 20f;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsDead) return;
        
        
        Block block = _chunkManager.GetVoxel(BlockPosition());
        IsInsideBlock = block != null && block.BlockProperties.HasCollision;
        
        if (IsInsideBlock)
        {

            Vector3 minBounds = BlockPosition();
            Vector3 maxBounds = minBounds + new Vector3(1.0f, 1.0f, 1.0f);
            
            Vector3 clampedPosition = CurrentPosition();

            float radius = 0.1f;
            clampedPosition.X = Mathf.Clamp(clampedPosition.X, minBounds.X + radius, maxBounds.X - radius);
            clampedPosition.Y = Mathf.Clamp(clampedPosition.Y, minBounds.Y + radius, maxBounds.Y);
            clampedPosition.Z = Mathf.Clamp(clampedPosition.Z, minBounds.Z + radius, maxBounds.Z - radius);

            SetCurrentPosition(clampedPosition);
        }

        ApplyGravity(delta);
        MoveAndSlide();
    }

    // -------------------------------------------------------------------------
    // Combat
    // -------------------------------------------------------------------------

    public void Damage(float amount)
    {
        if (IsDead) return;

        Health = Mathf.Max(Health - amount, 0f);
        EmitSignal(SignalName.Damaged, this, amount);

        if (IsDead)
            Die();
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Health = Mathf.Min(Health + amount, MaxHealth);
    }

    public void Die()
    {
        EmitSignal(SignalName.Died, this);
        QueueFree();
    }

    // -------------------------------------------------------------------------
    // Movement
    // -------------------------------------------------------------------------

    public void Move(Vector3 direction)
    {
        if (IsDead) return;
        Velocity = Velocity with { X = direction.X * MoveSpeed, Z = direction.Z * MoveSpeed };
    }

    public void LookToward(Vector3 worldTarget)
    {
        var dir    = (worldTarget - GlobalPosition).Normalized();
        NetHeadYaw = Mathf.RadToDeg(Mathf.Atan2(dir.X, dir.Z));
        HeadPitch  = Mathf.RadToDeg(Mathf.Asin(-dir.Y));
    }

    public void Jump(float force = 5f)
    {
        if (IsOnFloor())
            Velocity = Velocity with { Y = force };
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    private void ApplyGravity(double delta)
    {
        if (IsOnFloor()) return;

        float gravity = IsInsideBlock ? 0 : (9.8f * 3f);
        Velocity += Vector3.Down * gravity * (float)delta;
    }

    public Vector3I BlockPosition()
    {
        return new Vector3I(Mathf.FloorToInt(CurrentPosition().X), 
            Mathf.FloorToInt(CurrentPosition().Y), 
            Mathf.FloorToInt(CurrentPosition().Z));
    }

    public Vector3 CurrentPosition()
    {
        return new Vector3I(Mathf.FloorToInt(GlobalPosition.X), 
            Mathf.FloorToInt(GlobalPosition.Y - (_collision.Shape is BoxShape3D ? ((BoxShape3D)_collision.Shape).Size.Y / 2f: 0.9f)), 
            Mathf.FloorToInt(GlobalPosition.Z));
    }

    public void SetCurrentPosition(Vector3 pos)
    {
        GlobalPosition = new Vector3(pos.X,
            pos.Y + (_collision.Shape is BoxShape3D ? ((BoxShape3D)_collision.Shape).Size.Y / 2f : 0.9f), pos.Z);
    }
    
    public void SetBlockPosition(Vector3 pos)
    {
        SetCurrentPosition(new Vector3I(
            Mathf.FloorToInt(pos.X), 
            Mathf.FloorToInt(pos.Y), 
            Mathf.FloorToInt(pos.Z)));
    }
    
    
    
}