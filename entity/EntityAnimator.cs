using Godot;
using VoxelGame.entities;

public partial class EntityAnimator : Node
{
    private EntityModel _model;
    private Entity      _entity;
    private float       _ageInTicks;

    public void Setup(EntityModel model, Entity entity)
    {
        _model  = model;
        _entity = entity;
    }

    public override void _Process(double delta)
    {
        if (_model == null) return;

        _ageInTicks += (float)delta * 20f; // MC runs at 20 ticks/sec

        float limbSwing       = _entity.Velocity.Length();
        float limbSwingAmount = Mathf.Min(limbSwing * 0.4f, 1f);

        _model.SetupAnim(
            _entity,
            limbSwing,
            limbSwingAmount,
            _ageInTicks,
            _entity.NetHeadYaw,
            _entity.HeadPitch
        );

        // Flush all ModelPart poses to skeleton
        foreach (var field in _model.GetType().GetFields(
                     System.Reflection.BindingFlags.NonPublic |
                     System.Reflection.BindingFlags.Instance))
        {
            if (field.FieldType == typeof(ModelPart))
                ((ModelPart)field.GetValue(_model))?.Apply();
        }
    }
}