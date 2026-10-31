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
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        if(cameras.Count > 0)
        {
            activeCam = cameras[0];
            activeCam.onStart(mainCamera, player, inputBroker);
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
        player.GetComponent<OrientationController>().isRotateWithAim = activeCam.canRotateWithAim;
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
    }
}
