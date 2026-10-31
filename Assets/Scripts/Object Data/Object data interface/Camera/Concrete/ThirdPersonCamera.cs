using UnityEngine;

[CreateAssetMenu(fileName = "Third Person Camera", menuName = "Camera Data/Third Person Camera")]
public class ThirdPersonCamera : CameraData
{
    public float yaw, pitch, startPitch;
    public Vector3 offset;

    private Vector3 currentVel;

    public override void onEnter(Camera camera, Transform target, InputBroker input = null)
    {
        base.onEnter(camera, target, input);
    }

    public override void onExit()
    {
        base.onExit();
    }

    public override void onFixedUpdate(Camera camera, Transform target, float fixedDt, InputBroker input = null)
    {
        base.onFixedUpdate(camera, target, fixedDt, input);
               
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        
        camera.transform.position = Vector3.SmoothDamp(camera.transform.position, target.position + Vector3.up + (rotation * offset),ref currentVel,lerpValue);
        camera.transform.LookAt(target.position + Vector3.up);

        Vector3 forward = Vector3.Cross(camera.transform.right, Vector3.up);
        orientationProvider.setExplicitForward(forward);

        
    }

    public override void onLateUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        base.onLateUpdate(camera, target, dt, input);
    }

    public override void onStart(Camera camera, Transform target, InputBroker input = null)
    {
        base.onStart(camera, target, input);
        camera.transform.position = target.position + Vector3.up + offset;
        camera.transform.LookAt(target.position + Vector3.up);

        pitch = camera.transform.rotation.eulerAngles.x;
        if (pitch > 180)
        {
            pitch -= 360;
        }
        startPitch = pitch;
    }

    public override void onUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        pitch -= Input.GetAxisRaw("Mouse Y") * 3;
        yaw += Input.GetAxisRaw("Mouse X") * 3;
        pitch = Mathf.Clamp(pitch, -89.9f - startPitch, 89.9f - startPitch);

        base.onUpdate(camera, target, dt, input);
    }
}

