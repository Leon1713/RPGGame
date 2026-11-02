using UnityEngine;

/// <summary>
/// Base ScriptableObject data container and lifecycle interface for camera controllers.
/// </summary>
public abstract class CameraData : ScriptableObject
{
    public OrientationProvider orientationProvider;

    public bool canRotateWithAim;
    public virtual bool usesWorldMovementAxes => false;
    public enum cameraType
    {
        Top_Down,
        Third_Person
    }
    public cameraType type;
    public float lerpValue;
    public float fov;

    public virtual void onEnter(Camera camera, Transform target, InputBroker input = null) { }
    public virtual void onStart(Camera camera, Transform target, InputBroker input = null) { }
    public virtual void onUpdate(Camera camera, Transform target, float dt, InputBroker input = null) { }
    public virtual void onFixedUpdate(Camera camera, Transform target, float fixedDt, InputBroker input = null) { }
    public virtual void onLateUpdate(Camera camera, Transform target, float dt, InputBroker input = null) { }
    public virtual void onExit() { }
    public virtual void onDrawGizmos(Camera camera, Transform target) { }
}
