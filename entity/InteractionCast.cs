using Godot;

public partial class InteractionCast : RayCast3D
{
    public record RayHit(Vector3I RemovePosition, Vector3I AddPosition);

    public RayHit GetRayHit()
    {
        if (GetCollider() is not Chunk) return null;

        var point  = GetCollisionPoint();
        var normal = GetCollisionNormal();
        var pos    = (point - normal / 2f).Floor();
        var iPos   = new Vector3I((int)pos.X, (int)pos.Y, (int)pos.Z);

        return new RayHit(iPos, iPos + new Vector3I(
            Mathf.RoundToInt(normal.X),
            Mathf.RoundToInt(normal.Y),
            Mathf.RoundToInt(normal.Z)
        ));
    }
}