using UnityEngine;

/// <summary>
/// Marks a collider (or any of its children) as an icy surface for LocomotionController.
/// Slipperiness blends between normal ground handling (0) and full ice handling (1)
/// as configured in LocomotionData's Ice section. Disable the component to make the surface normal ground.
/// </summary>
public class IceSurface : MonoBehaviour
{
    [Range(0f, 1f)]
    public float slipperiness = 1f;
}
