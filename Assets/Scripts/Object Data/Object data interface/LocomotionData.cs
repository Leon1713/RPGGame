using UnityEngine;

[CreateAssetMenu(fileName = "LocomotionData", menuName = "Scriptable Objects/LocomotionData")]
public class LocomotionData : ScriptableObject
{
    [Header("Movement")]
    public float maxSpeed;
    public float acceleration;
    public float deceleration;
    [Header("Jump")]
    public float drag;
    public float jumpForce;
    [Header("Buffer time")]
    public float lastJumpBufferTime;
    public float lastGroundBufferTime;

    [Header("Ice")]
    [Tooltip("Multiplier on acceleration while on ice (lower = slower to build speed / turn)")]
    [Range(0f, 1f)] public float iceAccelerationMultiplier = 0.25f;
    [Tooltip("Multiplier on deceleration while on ice (lower = longer slide when releasing input)")]
    [Range(0f, 1f)] public float iceDecelerationMultiplier = 0.05f;
    [Tooltip("Multiplier on max speed while on ice")]
    public float iceMaxSpeedMultiplier = 1.2f;
    [Tooltip("Scale of gravity pulling the character down icy slopes (0 = no sliding down slopes)")]
    public float iceSlopeGravityScale = 1f;
    [Tooltip("Downhill speed at which icy slope sliding stops accelerating")]
    public float iceMaxSlideSpeed = 12f;
    [Tooltip("Keep reduced (ice) air control after jumping/falling off ice, so momentum is preserved")]
    public bool iceAffectsAirControl = true;
    [Tooltip("Keep sliding on ice while movement is locked (e.g. attacking) instead of stopping instantly")]
    public bool iceSlideWhileLocked = true;
    [Tooltip("Treat any ground whose PhysicsMaterial dynamic friction is at or below the threshold as ice")]
    public bool detectIceByFriction = true;
    public float iceFrictionThreshold = 0.05f;
}
