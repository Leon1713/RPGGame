using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages active camera profiles, delegates lifecycle updates to CameraData, and exposes gizmo visualization.
/// </summary>
public class CameraController : MonoBehaviour
{
    public InputBroker inputBroker;
    public Camera mainCamera;
    public Transform player;
    CameraData activeCam = null;
    public List<CameraData> cameras;
    public int currentCameraIndex = 0;
    private OrientationController orientationController;

    public Transform IKTarget;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (player != null)
        {
            orientationController = player.GetComponent<OrientationController>();
        }

        if (cameras != null && cameras.Count > 0)
        {
            activeCam = cameras[0];
            currentCameraIndex = 0;
            activeCam.onStart(mainCamera, player, inputBroker);
            configureOrientation();
        }
    }

    // just in case u want to add camera type on the fly
    public void register(CameraData c)
    {
        cameras.Add(c);
    }

    // Update is called once per frame
    void Update()
    {
        if (!activeCam)
            return;
        activeCam.onUpdate(mainCamera, player, Time.deltaTime, inputBroker);
        IKTarget.position = orientationController.orientationProvider.lookAtPosition;
        configureOrientation();
    }

    private void LateUpdate()
    {
        if (!activeCam)
            return;
        activeCam.onLateUpdate(mainCamera, player, Time.deltaTime, inputBroker);
    }

    private void FixedUpdate()
    {
        if (!activeCam)
            return;
        activeCam.onFixedUpdate(mainCamera, player, Time.fixedDeltaTime, inputBroker);
    }

    private void OnDrawGizmos()
    {
        CameraData camToDraw = activeCam;
        if (camToDraw == null && cameras != null && currentCameraIndex >= 0 && currentCameraIndex < cameras.Count)
        {
            camToDraw = cameras[currentCameraIndex];
        }

        if (camToDraw != null)
        {
            camToDraw.onDrawGizmos(mainCamera, player);
        }
    }

    public void nextCamera()
    {
        if (cameras.Count == 0)
            return;
        int nextIndex = (currentCameraIndex + 1) % cameras.Count;
        switchCamera(nextIndex);
        currentCameraIndex = nextIndex;
    }

    public void switchCamera(int index)
    {
        if (!ListExtensions.TryGetAtIndex<CameraData>(cameras, index, out CameraData active))
        {
            return;
        }

        if (activeCam)
            activeCam.onExit();
        activeCam = cameras[index];
        activeCam.onEnter(mainCamera, player, inputBroker);
        configureOrientation();
    }

    private void configureOrientation()
    {
        if (orientationController == null || activeCam == null) return;
        orientationController.isRotateWithAim = activeCam.canRotateWithAim;
        orientationController.setMovementReference(
            mainCamera != null ? mainCamera.transform : null, activeCam.usesWorldMovementAxes);
    }
}
