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

    [Header("Optional Custom Crosshair UI")]
    [Tooltip("Optional UI GameObject to toggle when aiming in Third-Person. If left empty, a built-in procedural crosshair is drawn automatically.")]
    public GameObject customCrosshairUI;

    private static Texture2D s_CrosshairTex;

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

        if (customCrosshairUI != null)
        {
            bool showCustom = activeCam is ThirdPersonCamera tpc && tpc.showCrosshairWhenAiming && tpc.IsAiming;
            if (customCrosshairUI.activeSelf != showCustom)
                customCrosshairUI.SetActive(showCustom);
        }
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

    private void OnGUI()
    {
        if (customCrosshairUI != null)
            return;

        if (!(activeCam is ThirdPersonCamera tpc) || !tpc.showCrosshairWhenAiming || tpc.AimWeight <= 0.01f)
            return;

        if (s_CrosshairTex == null)
        {
            s_CrosshairTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            s_CrosshairTex.SetPixel(0, 0, Color.white);
            s_CrosshairTex.Apply();
        }

        float alpha = Mathf.Clamp01(tpc.AimWeight);
        Color mainCol = tpc.crosshairColor;
        mainCol.a *= alpha;
        Color outlineCol = new Color(0f, 0f, 0f, 0.65f * alpha);

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        // Slightly tighten the gap as aim zooms in
        float gap = Mathf.Lerp(tpc.crosshairGap * 1.8f, tpc.crosshairGap, alpha);
        float len = tpc.crosshairSize;
        float thick = tpc.crosshairThickness;
        float halfThick = thick * 0.5f;

        // Left, Right, Top, Bottom bars
        DrawCrosshairRect(new Rect(cx - gap - len, cy - halfThick, len, thick), mainCol, outlineCol);
        DrawCrosshairRect(new Rect(cx + gap, cy - halfThick, len, thick), mainCol, outlineCol);
        DrawCrosshairRect(new Rect(cx - halfThick, cy - gap - len, thick, len), mainCol, outlineCol);
        DrawCrosshairRect(new Rect(cx - halfThick, cy + gap, thick, len), mainCol, outlineCol);

        if (tpc.showCenterDot)
        {
            float dotSize = Mathf.Max(2f, thick);
            float halfDot = dotSize * 0.5f;
            DrawCrosshairRect(new Rect(cx - halfDot, cy - halfDot, dotSize, dotSize), mainCol, outlineCol);
        }
    }

    private static void DrawCrosshairRect(Rect rect, Color fill, Color outline)
    {
        Color prev = GUI.color;
        GUI.color = outline;
        GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), s_CrosshairTex);
        GUI.color = fill;
        GUI.DrawTexture(rect, s_CrosshairTex);
        GUI.color = prev;
    }
}
