using UnityEngine;

/// <summary>
/// Top-down fixed angle camera profile with cursor-plane raycasting.
/// </summary>
[CreateAssetMenu(fileName = "Top down camera", menuName = "Camera Data/Top Down Camera")]
public class TopDownCamera : CameraData
{
    public Collider[] zones;
    public Collider currentZone;
    public override bool usesWorldMovementAxes => true;
    public float angle;

    public float distance = 16;
    public Vector3 offset = new Vector3(0f, 0f, -10f);
    private Quaternion rotationEuler;
    private Vector3 currentVelocity;


    public override void onStart(Camera camera, Transform target, InputBroker input = null)
    {
        base.onStart(camera, target, input);
        if (target == null || camera == null) return;
        rotationEuler = Quaternion.Euler(new Vector3(angle, 0, 0));
        Vector3 desiredPos = target.position + offset + Vector3.up * distance; 
        camera.transform.rotation = rotationEuler;
        currentVelocity = Vector3.zero;
        camera.transform.position = desiredPos;
    }
    public override void onUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        base.onUpdate(camera, target, dt, input);

    }
    public override void onEnter(Camera camera, Transform target, InputBroker input = null)
    {
        base.onEnter(camera, target, input);
        Cursor.lockState = CursorLockMode.Confined;
    }

    public override void onLateUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        base.onLateUpdate(camera, target, dt, input);
        if (target == null || camera == null) return;

        Vector3 desiredPos = target.position + offset + Vector3.up * distance;
        camera.transform.position = Vector3.SmoothDamp(camera.transform.position, desiredPos, ref currentVelocity, lerpValue);
        rotationEuler = Quaternion.Euler(new Vector3(angle, 0, 0));
        camera.transform.rotation = rotationEuler;

        Vector2 mousePos = input != null ? input.getMousePos() : (Vector2)Input.mousePosition;
        Ray ray = camera.ScreenPointToRay(mousePos);
        Plane plane = new Plane(Vector3.up, new Vector3(0f, target.position.y, 0f));
        if (plane.Raycast(ray, out float enterDist))
        {
            Vector3 worldHitPoint = ray.GetPoint(enterDist);
            if (orientationProvider != null)
            {
                orientationProvider.updateOrientation(worldHitPoint, target.transform.position);
            }
        }
    }

    public override void onFixedUpdate(Camera camera, Transform target, float fixedDt, InputBroker input = null)
    {
        base.onFixedUpdate(camera, target, fixedDt, input);
    }

    public override void onExit()
    {
        base.onExit();
    }
}
