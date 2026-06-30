using Godot;
using VoxelGame.entities;

public class ZombieModel : EntityModel
{
    private ModelPart head;
    private ModelPart body;
    private ModelPart rightArm;
    private ModelPart leftArm;
    private ModelPart rightLeg;
    private ModelPart leftLeg;

    public override void CreateBodyLayer()
    {
        head     = AddPart("head",     new ModelPart.Builder()
            .AddBox(-4f, -8f, -4f, 8f, 8f, 8f, uv: (0, 0))
            .Pivot(0f, 0f, 0f)
            .Build());

        body     = AddPart("body",     new ModelPart.Builder()
            .AddBox(-4f, 0f, -2f, 8f, 12f, 4f, uv: (16, 16))
            .Pivot(0f, 0f, 0f)
            .Build());

        rightArm = AddPart("right_arm", new ModelPart.Builder()
            .AddBox(-3f, -2f, -2f, 4f, 12f, 4f, uv: (40, 16))
            .Pivot(-5f, 2f, 0f)
            .Build());

        leftArm  = AddPart("left_arm", new ModelPart.Builder()
            .AddBox(-1f, -2f, -2f, 4f, 12f, 4f, uv: (32, 48))
            .Pivot(5f, 2f, 0f)
            .Build());

        rightLeg = AddPart("right_leg", new ModelPart.Builder()
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f, uv: (0, 16))
            .Pivot(-2f, 12f, 0f)
            .Build());

        leftLeg  = AddPart("left_leg", new ModelPart.Builder()
            .AddBox(-2f, 0f, -2f, 4f, 12f, 4f, uv: (16, 48))
            .Pivot(2f, 12f, 0f)
            .Build());
    }

    public override void SetupAnim(Entity entity, float limbSwing, float limbSwingAmount,
        float ageInTicks, float netHeadYaw, float headPitch)
    {
        head.xRot = headPitch  * Mathf.Pi / 180f;
        head.yRot = netHeadYaw * Mathf.Pi / 180f;

        rightArm.xRot =  Mathf.Cos(limbSwing * 0.6662f)              * limbSwingAmount;
        leftArm.xRot  = -Mathf.Cos(limbSwing * 0.6662f)              * limbSwingAmount;
        rightLeg.xRot = -Mathf.Cos(limbSwing * 0.6662f + Mathf.Pi)   * limbSwingAmount;
        leftLeg.xRot  =  Mathf.Cos(limbSwing * 0.6662f + Mathf.Pi)   * limbSwingAmount;

        rightArm.xRot -= 1.2f;
        leftArm.xRot  -= 1.2f;
    }
}