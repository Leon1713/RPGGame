using UnityEngine;

public interface IKnockbackable
{
    Vector3 Velocity { get; }
    void ApplyKnockback(Vector3 velocityChange);
}
