using System.Collections.Generic;
using Godot;
using VoxelGame.entities;

public abstract class EntityModel
{
    private Skeleton3D _skeleton;
    private readonly Dictionary<string, ModelPart> _parts = new();

    protected ModelPart AddPart(string name, ModelPart part)
    {
        _parts[name] = part;
        return part;
    }

    public void BakeToSkeleton(Skeleton3D skeleton)
    {
        _skeleton = skeleton;
        CreateBodyLayer(); // builds parts + bakes geometry into skeleton
        foreach (var (name, part) in _parts)
            part.Bind(skeleton, name);
    }

    public abstract void CreateBodyLayer();
    public abstract void SetupAnim(Entity entity, float limbSwing, float limbSwingAmount,
        float ageInTicks, float netHeadYaw, float headPitch);
}