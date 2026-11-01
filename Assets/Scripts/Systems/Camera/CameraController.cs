using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public InputBroker inputBroker;
    public Camera mainCamera;
    public Transform player;
    CameraData activeCam = null;
    public List<CameraData> cameras;
    public int currentCameraIndex = 0;
    private OrientationController orientationController;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        orientationController = player.GetComponent<OrientationController>();
        if(cameras.Count > 0)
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
        if(!ListExtensions.TryGetAtIndex<CameraData>(cameras,index, out CameraData active))
        {
            return;
        }

        if(activeCam)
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
