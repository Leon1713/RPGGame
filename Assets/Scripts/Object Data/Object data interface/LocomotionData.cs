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
}
