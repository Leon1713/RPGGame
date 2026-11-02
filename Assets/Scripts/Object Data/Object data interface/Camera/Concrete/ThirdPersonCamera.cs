using UnityEngine;
using UnityEngine.UIElements;

[CreateAssetMenu(fileName = "Third Person Camera", menuName = "Camera Data/Third Person Camera")]
public class ThirdPersonCamera : CameraData
{
    [Header("Camera Distance & Height")]
    public float distance = 5.0f;
    public float targetHeight = 1.5f;

    [Header("Rotation Limits")]
    public float minPitch = -20f;
    public float maxPitch = 60f;
    public float mouseSensitivity = 3f;

    public float defaultPitch = 15f;

    [System.NonSerialized] private float yawInput;
    [System.NonSerialized] private float pitchInput;
    [System.NonSerialized] private Vector3 offsetVelocity;
    [System.NonSerialized] private float distanceVelocity;
    [System.NonSerialized] private float pitchVelocity;
    [System.NonSerialized] private float currentDistance;
    [System.NonSerialized] private float currentPitch;
    [System.NonSerialized] private Vector3 currentOffSet;
    [System.NonSerialized] private Vector3 currentPivot;


    public override void onEnter(Camera camera, Transform target, InputBroker input = null)
    {
        base.onEnter(camera, target, input);
        ResetState(camera, target);
    }

    public override void onStart(Camera camera, Transform target, InputBroker input = null)
    {
        base.onStart(camera, target, input);
        ResetState(camera, target);
    }

    private void ResetState(Camera camera, Transform target)
    {
        if (target != null)
        {
            yawInput = target.eulerAngles.y;
        }

        pitchInput = defaultPitch;
        currentDistance = Vector3.Distance(target.position + Vector3.up * targetHeight, camera.transform.position);
        Vector3 flatForward = new Vector3(camera.transform.forward.x, 0f, camera.transform.forward.z).normalized;
        float pitchAngle = Vector3.Angle(flatForward, camera.transform.forward);
        Vector3 pivot = target.position + Vector3.up * targetHeight;
        // Unity's forward vector y-axis tells us if we are looking up or down
        currentPitch = (camera.transform.forward.y > 0) ? -pitchAngle : pitchAngle;
        //yawInput = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
        
        distanceVelocity = 0.0f;
        pitchVelocity = 0.0f;
        offsetVelocity = Vector3.zero;
        currentPivot = pivot;


    }

    public override void onUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        base.onUpdate(camera, target, dt, input);

        yawInput += Input.GetAxisRaw("Mouse X") * mouseSensitivity;
        pitchInput -= Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
        pitchInput = Mathf.Clamp(pitchInput, minPitch, maxPitch);
    }

    public override void onLateUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        base.onLateUpdate(camera, target, dt, input);

        if (target == null || camera == null) return;

        // Smoothly interpolate the camera's position and rotation
        currentDistance = Mathf.SmoothDamp(currentDistance, distance, ref distanceVelocity, lerpValue);
        currentPitch = Mathf.SmoothDamp(currentPitch, pitchInput, ref pitchVelocity, lerpValue);
        currentPivot = Vector3.SmoothDamp(currentPivot, target.position + Vector3.up * targetHeight, ref offsetVelocity, lerpValue);
        Quaternion rotation = Quaternion.Euler(currentPitch, yawInput, 0f);

        currentOffSet = (rotation * Vector3.back * currentDistance);

        Vector3 desiredPosition = currentPivot + currentOffSet;

        //cast ray from player to camera position to check if there is an object in between
        Ray ray = new Ray(currentPivot, desiredPosition - currentPivot);
        Debug.DrawRay(ray.origin, ray.direction * currentDistance);
        if(Physics.Raycast(ray, out RaycastHit hit, currentDistance ))
        {
            desiredPosition = hit.point;

        }

        camera.transform.position = desiredPosition;
        camera.transform.rotation = rotation;

        if (orientationProvider != null)
        {
            Vector3 forward = Vector3.Cross(camera.transform.right, Vector3.up);
            orientationProvider.setExplicitForward(forward);
        }
    }
}