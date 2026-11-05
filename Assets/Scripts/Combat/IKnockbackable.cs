using UnityEngine;

/// <summary>
/// Interface for entities that can receive knockback or recoil velocity changes.
/// </summary>
public interface IKnockbackable
{
    Vector3 Velocity { get; }
    void ApplyKnockback(Vector3 velocityChange);
}
