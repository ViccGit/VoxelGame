using Godot;
using System.Collections.Generic;

namespace VoxelGame.entities;

public record CubeDefinition(
    float X, float Y, float Z,
    float W, float H, float D,
    int U,   int V,
    bool Mirror = false
);

public class ModelPart
{
    private Skeleton3D _skeleton;
    private int        _boneIdx = -1;

    public float xRot, yRot, zRot;
    public float x,    y,    z;

    internal List<CubeDefinition> Cubes { get; init; } = new();
    internal Vector3 Pivot              { get; init; }

    internal ModelPart(Builder builder)
    {
        Cubes = builder.Cubes;
        Pivot = builder.PivotValue;
    }

    public void Bind(Skeleton3D skeleton, string boneName)
    {
        _skeleton = skeleton;
        _boneIdx  = skeleton.FindBone(boneName);
    }

    public void Apply()
    {
        if (_skeleton == null || _boneIdx == -1) return;

        var rest = _skeleton.GetBoneRest(_boneIdx);
        _skeleton.SetBonePose(_boneIdx, new Transform3D(
            rest.Basis * Basis.FromEuler(new Vector3(xRot, yRot, zRot)),
            rest.Origin + new Vector3(x, y, z) * (1f / 16f)
        ));
    }

    // -------------------------------------------------------------------------
    // Builder
    // -------------------------------------------------------------------------

    public class Builder
    {
        internal readonly List<CubeDefinition> Cubes = new();
        internal Vector3 PivotValue;

        public Builder AddBox(float x, float y, float z,
            float w, float h, float d,
            (int u, int v) uv, bool mirror = false)
        {
            Cubes.Add(new CubeDefinition(x, y, z, w, h, d, uv.u, uv.v, mirror));
            return this;
        }

        public Builder Pivot(float x, float y, float z)
        {
            PivotValue = new Vector3(x, y, z);
            return this;
        }

        public ModelPart Build() => new(this);
    }
}