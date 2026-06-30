using Godot;
using System.Diagnostics.CodeAnalysis;
using VoxelGame.entities;
using VoxelGame.util;

public class EntityRegistry : RegistryBase<EntityDefinition>
{
    private readonly PackedScene _entityScene =
        GD.Load<PackedScene>("res://entity/entity.tscn");

    // -------------------------------------------------------------------------
    // Typed API
    // -------------------------------------------------------------------------

    public EntityDefinition Register(ResourceLocation id, EntityDefinition def)
    {
        if (!TryRegisterInternal(id, def))
            return GetInternal(id)!; 
            
        return def;
    }

    public EntityDefinition? Get(ResourceLocation id) => GetInternal(id);

    public bool TryGet(ResourceLocation id, [NotNullWhen(true)] out EntityDefinition? def) =>
        TryGetInternal(id, out def);

    // -------------------------------------------------------------------------
    // Spawning
    // -------------------------------------------------------------------------

    public Entity? Spawn(ResourceLocation id, Node parent, Vector3 position = default)
    {
        if (!TryGet(id, out var def))
        {
            GD.PrintErr($"[EntityRegistry] Unknown entity: {id}");
            return null;
        }

        var entity = _entityScene.Instantiate<Entity>();

        if (!string.IsNullOrEmpty(def.ScriptPath))
            entity.SetScript(GD.Load(def.ScriptPath));

        parent.AddChild(entity);
        entity.GlobalPosition = position;
        entity.Setup(def);

        if (def.ModelClass != null)
        {
            var skeleton = new Skeleton3D { Name = "Skeleton" };
            entity.AddChild(skeleton);

            var model = (EntityModel)System.Activator.CreateInstance(def.ModelClass)!;
            model.BakeToSkeleton(skeleton);

            var animator = new EntityAnimator();
            animator.Setup(model, entity);
            entity.AddChild(animator);
            entity.AttachAnimator(animator);
        }

        return entity;
    }
}