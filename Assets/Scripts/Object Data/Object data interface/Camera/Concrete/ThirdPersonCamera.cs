using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Third-person orbital camera with over-the-shoulder aim mode, whisker collision system, and debug visualization.
/// Features dynamic ADS/Aim zooming, shoulder swapping, multi-ray geometry probing, and asymmetric smoothing.
/// </summary>
[CreateAssetMenu(fileName = "Third Person Camera", menuName = "Camera Data/Third Person Camera")]
public class ThirdPersonCamera : CameraData
{
    [Header("Camera Distance & Height")]
    [Tooltip("Target distance of the camera from the pivot point.")]
    public float distance = 5.0f;

    [Tooltip("Height offset of the pivot point above the target's origin.")]
    public float targetHeight = 1.5f;

    [Header("Rotation Limits")]
    [Tooltip("Minimum vertical pitch angle in degrees (looking down).")]
    public float minPitch = -20f;

    [Tooltip("Maximum vertical pitch angle in degrees (looking up).")]
    public float maxPitch = 60f;

    [Tooltip("Mouse rotation sensitivity multiplier.")]
    public float mouseSensitivity = 3f;

    [Tooltip("Initial pitch angle on enter/start.")]
    public float defaultPitch = 15f;

    [Header("Aim Mode (Over-The-Shoulder)")]
    [Tooltip("Enable over-the-shoulder aim mode.")]
    public bool enableAimMode = true;

    [Tooltip("Key or mouse button to hold for aiming (default: Right Click / Mouse1).")]
    public KeyCode aimKey = KeyCode.Mouse1;

    [Tooltip("Key to swap between right and left shoulder (default: Middle Click / Mouse2).")]
    public KeyCode switchShoulderKey = KeyCode.Mouse2;

    [Tooltip("Camera boom distance while aiming.")]
    public float aimDistance = 2.2f;

    [Tooltip("Over-the-shoulder offset in camera local coordinates (X = Lateral, Y = Vertical).")]
    public Vector3 shoulderOffset = new Vector3(0.65f, 0.1f, 0f);

    [Tooltip("Camera Field of View while aiming (zooms in).")]
    public float aimFOV = 45f;

    [Tooltip("Default camera Field of View when not aiming.")]
    public float defaultFOV = 60f;

    [Tooltip("Mouse sensitivity multiplier while aiming for precise crosshair control.")]
    [Range(0.1f, 1f)] public float aimSensitivityMultiplier = 0.7f;

    [Tooltip("Transition smoothing time between normal and aim mode.")]
    public float aimTransitionTime = 0.12f;

    [Tooltip("Whether the character automatically rotates to match camera aim while aiming.")]
    public bool rotateCharacterWhenAiming = true;

    [Header("Crosshair (Aim Mode)")]
    [Tooltip("Show a screen-center crosshair while holding the aim key in third-person mode.")]
    public bool showCrosshairWhenAiming = true;

    [Tooltip("Primary color of the aim crosshair.")]
    public Color crosshairColor = new Color(1f, 1f, 1f, 0.9f);

    [Tooltip("Length of each crosshair tick mark in pixels.")]
    public float crosshairSize = 10f;

    [Tooltip("Thickness of each crosshair tick mark in pixels.")]
    public float crosshairThickness = 2f;

    [Tooltip("Gap from the center of the screen to each tick mark in pixels.")]
    public float crosshairGap = 6f;

    [Tooltip("Draw a center dot inside the crosshair.")]
    public bool showCenterDot = true;

    [Header("Whisker Collision System")]
    [Tooltip("Layers the camera will collide with (excludes Player, UI, and Ignore Raycast by default).")]
    public LayerMask collisionLayers = ~((1 << 2) | (1 << 5) | (1 << 7));

    [Tooltip("Whether the collision system should interact with trigger colliders.")]
    public QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

    [Tooltip("Minimum allowable distance between camera and pivot when completely obstructed.")]
    public float minDistance = 0.4f;

    [Tooltip("Buffer distance (skin width) kept between the camera and hit surfaces to prevent near-clip plane clipping.")]
    public float collisionMargin = 0.25f;

    [Tooltip("Radial spread distance for corner and lateral whiskers around the camera boom.")]
    public float whiskerRadius = 0.25f;

    [Tooltip("When enabled and a Camera reference is present, whisker spread is dynamically scaled to match the camera's near clip plane dimensions.")]
    public bool useFrustumDimensions = true;

    [Tooltip("Include 4 lateral/cross whiskers (Top, Bottom, Left, Right) in addition to the 4 corner whiskers and center boom ray (9 rays total vs 5).")]
    public bool includeEdgeWhiskers = true;

    [Tooltip("Instantly snap camera forward when entering collision to prevent any geometry clipping.")]
    public bool instantOcclusionSnap = true;

    [Tooltip("Damping time when snapping in towards collision if instant snap is disabled.")]
    public float occlusionSnapTime = 0.02f;

    [Tooltip("Smooth damping time when extending back out to open space after clearing an obstacle.")]
    public float collisionRecoveryTime = 0.2f;

    [Header("Whisker Visualization")]
    [Tooltip("Master toggle for debug ray and gizmo drawing.")]
    public bool showDebugVisualization = true;

    [Tooltip("Draw whisker rays via Debug.DrawLine in Game View and Scene View during runtime.")]
    public bool showInGameView = true;

    [Tooltip("Draw rich Scene View Gizmos showing whiskers, hit points, surface normals, and camera clearance volume.")]
    public bool showGizmos = true;

    [Tooltip("Color of clear, unobstructed whiskers.")]
    public Color clearWhiskerColor = new Color(0.2f, 1f, 0.3f, 0.75f);

    [Tooltip("Color of whiskers that hit geometry.")]
    public Color hitWhiskerColor = new Color(1f, 0.2f, 0.2f, 1f);

    [Tooltip("Color of the obstructed segment of a hit whisker extending past the hit point.")]
    public Color penetrationWhiskerColor = new Color(1f, 0.5f, 0f, 0.25f);

    [Tooltip("Color of the active camera boom from pivot to final camera position.")]
    public Color resolvedBoomColor = new Color(0f, 0.85f, 1f, 0.9f);

    [Tooltip("Color of the camera clearance volume / near-plane box.")]
    public Color cameraVolumeColor = new Color(1f, 0.92f, 0.016f, 0.6f);

    [System.NonSerialized] private float yawInput;
    [System.NonSerialized] private float pitchInput;
    [System.NonSerialized] private Vector3 offsetVelocity;
    [System.NonSerialized] private float distanceVelocity;
    [System.NonSerialized] private float pitchVelocity;
    [System.NonSerialized] private float currentDistance;
    [System.NonSerialized] private float currentPitch;
    [System.NonSerialized] private Vector3 currentOffSet;
    [System.NonSerialized] private Vector3 currentPivot;

    [System.NonSerialized] private float currentCollisionDistance;
    [System.NonSerialized] private float collisionDistanceVelocity;
    [System.NonSerialized] private List<CameraWhisker> activeWhiskers = new List<CameraWhisker>(9);
    [System.NonSerialized] private Vector3 lastResolvedPosition;
    [System.NonSerialized] private Quaternion lastResolvedRotation;
    [System.NonSerialized] private float lastHalfWidth = 0.25f;
    [System.NonSerialized] private float lastHalfHeight = 0.25f;

    // Aim mode runtime state
    [System.NonSerialized] private bool isAiming;
    [System.NonSerialized] private bool isLeftShoulder;
    [System.NonSerialized] private float aimWeight;
    [System.NonSerialized] private float aimWeightVelocity;
    [System.NonSerialized] private Vector3 currentShoulderOffset;
    [System.NonSerialized] private Vector3 shoulderOffsetVelocity;
    [System.NonSerialized] private float fovVelocity;

    public bool IsAiming => isAiming;
    public float AimWeight => aimWeight;

    private static readonly RaycastHit[] s_HitBuffer = new RaycastHit[16];

    [System.Serializable]
    public struct CameraWhisker
    {
        public string name;
        public Vector3 localOffset;
        public Vector3 origin;
        public Vector3 target;
        public Vector3 direction;
        public float maxDistance;
        public bool hasHit;
        public RaycastHit hit;
        public float safeBoomDistance;
    }

    public override void onEnter(Camera camera, Transform target, InputBroker input = null)
    {
        base.onEnter(camera, target, input);
        ResetState(camera, target);
        Cursor.lockState = CursorLockMode.Locked;
    }

    public override void onStart(Camera camera, Transform target, InputBroker input = null)
    {
        base.onStart(camera, target, input);
        ResetState(camera, target);
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void ResetState(Camera camera, Transform target)
    {
        if (target != null)
        {
            yawInput = target.eulerAngles.y;
        }

        pitchInput = defaultPitch;

        Vector3 pivot = target != null ? target.position + Vector3.up * targetHeight : Vector3.zero;
        if (camera != null && target != null)
        {
            currentDistance = Vector3.Distance(pivot, camera.transform.position);
            Vector3 flatForward = new Vector3(camera.transform.forward.x, 0f, camera.transform.forward.z).normalized;
            float pitchAngle = Vector3.Angle(flatForward, camera.transform.forward);
            currentPitch = (camera.transform.forward.y > 0) ? -pitchAngle : pitchAngle;
            camera.fieldOfView = defaultFOV;
        }
        else
        {
            currentDistance = distance;
            currentPitch = defaultPitch;
        }

        currentCollisionDistance = currentDistance;
        distanceVelocity = 0.0f;
        pitchVelocity = 0.0f;
        offsetVelocity = Vector3.zero;
        collisionDistanceVelocity = 0.0f;
        currentPivot = pivot;
        lastResolvedPosition = pivot + Quaternion.Euler(currentPitch, yawInput, 0f) * Vector3.back * currentCollisionDistance;
        lastResolvedRotation = Quaternion.Euler(currentPitch, yawInput, 0f);

        aimWeight = 0f;
        aimWeightVelocity = 0f;
        currentShoulderOffset = Vector3.zero;
        shoulderOffsetVelocity = Vector3.zero;
        fovVelocity = 0f;
        isAiming = false;
        isLeftShoulder = false;
    }

    public override void onUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        base.onUpdate(camera, target, dt, input);

        if (enableAimMode && Input.GetKeyDown(switchShoulderKey))
        {
            isLeftShoulder = !isLeftShoulder;
        }

        float sensitivity = mouseSensitivity * Mathf.Lerp(1f, aimSensitivityMultiplier, aimWeight);
        yawInput += Input.GetAxisRaw("Mouse X") * sensitivity;
        pitchInput -= Input.GetAxisRaw("Mouse Y") * sensitivity;
        pitchInput = Mathf.Clamp(pitchInput, minPitch, maxPitch);
    }

    public override void onLateUpdate(Camera camera, Transform target, float dt, InputBroker input = null)
    {
        base.onLateUpdate(camera, target, dt, input);

        if (target == null || camera == null) return;

        // 1. Evaluate Aim Mode state and transition
        bool wantsAim = enableAimMode && Input.GetKey(aimKey);
        aimWeight = Mathf.SmoothDamp(aimWeight, wantsAim ? 1f : 0f, ref aimWeightVelocity, aimTransitionTime);
        isAiming = aimWeight > 0.05f;

        if (rotateCharacterWhenAiming)
        {
            canRotateWithAim = isAiming;
        }

        // 2. Smooth Field of View (ADS Zoom)
        float targetFOV = Mathf.Lerp(defaultFOV, aimFOV, aimWeight);
        camera.fieldOfView = Mathf.SmoothDamp(camera.fieldOfView, targetFOV, ref fovVelocity, aimTransitionTime);

        // 3. Smooth distance, pitch, and pivot position
        float targetNominalDistance = Mathf.Lerp(distance, aimDistance, aimWeight);
        currentDistance = Mathf.SmoothDamp(currentDistance, targetNominalDistance, ref distanceVelocity, lerpValue);
        currentPitch = Mathf.SmoothDamp(currentPitch, pitchInput, ref pitchVelocity, lerpValue);
        currentPivot = Vector3.SmoothDamp(currentPivot, target.position + Vector3.up * targetHeight, ref offsetVelocity, lerpValue);

        Quaternion rotation = Quaternion.Euler(currentPitch, yawInput, 0f);

        // 4. Calculate Shoulder Offset (with wall clearance check)
        Vector3 targetShoulder = wantsAim
            ? new Vector3(isLeftShoulder ? -shoulderOffset.x : shoulderOffset.x, shoulderOffset.y, shoulderOffset.z)
            : Vector3.zero;
        currentShoulderOffset = Vector3.SmoothDamp(currentShoulderOffset, targetShoulder, ref shoulderOffsetVelocity, aimTransitionTime);

        Vector3 shoulderWorld = rotation * currentShoulderOffset;
        Vector3 whiskerOrigin = currentPivot;

        if (shoulderWorld.sqrMagnitude > 0.0001f)
        {
            float shoulderDist = shoulderWorld.magnitude;
            Vector3 shoulderDir = shoulderWorld / shoulderDist;
            if (Physics.Raycast(currentPivot, shoulderDir, out RaycastHit sHit, shoulderDist + collisionMargin, collisionLayers, triggerInteraction))
            {
                if (target == null || (sHit.collider.transform != target && !sHit.collider.transform.IsChildOf(target)))
                {
                    float clearDist = Mathf.Max(sHit.distance - collisionMargin, 0f);
                    shoulderWorld = shoulderDir * clearDist;
                }
            }
            whiskerOrigin = currentPivot + shoulderWorld;
        }

        // 5. Perform Whisker Collision resolution from the shoulder origin
        float minSafeDistance = ResolveWhiskerCollisions(camera, target, whiskerOrigin, rotation, currentDistance);

        if (minSafeDistance < currentCollisionDistance)
        {
            if (instantOcclusionSnap)
            {
                currentCollisionDistance = minSafeDistance;
                collisionDistanceVelocity = 0f;
            }
            else
            {
                currentCollisionDistance = Mathf.SmoothDamp(
                    currentCollisionDistance,
                    minSafeDistance,
                    ref collisionDistanceVelocity,
                    Mathf.Max(occlusionSnapTime, 0.001f));
            }
        }
        else
        {
            currentCollisionDistance = Mathf.SmoothDamp(
                currentCollisionDistance,
                minSafeDistance,
                ref collisionDistanceVelocity,
                Mathf.Max(collisionRecoveryTime, 0.001f));
        }

        // 6. Set camera position and rotation
        currentOffSet = shoulderWorld + (rotation * Vector3.back * currentCollisionDistance);
        Vector3 finalPosition = currentPivot + currentOffSet;

        camera.transform.position = finalPosition;
        camera.transform.rotation = rotation;

        lastResolvedPosition = finalPosition;
        lastResolvedRotation = rotation;
        // get hitPoint
        Ray ray = new Ray(camera.transform.position, camera.transform.forward);
        LayerMask aimMask = ~(1 << target.gameObject.layer);
        Vector3 aimPoint = Vector3.zero;
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, aimMask, QueryTriggerInteraction.Ignore))
        {
            aimPoint = hit.point;
        }
        if (orientationProvider != null)
        {
            Vector3 forward = Vector3.Cross(camera.transform.right, Vector3.up);
            orientationProvider.setExplicitForward(forward);
            if (aimPoint != Vector3.zero)
            {
                orientationProvider.lookAtPosition = aimPoint;
            }
            else
            {
                orientationProvider.lookAtPosition = camera.transform.position + camera.transform.forward.normalized * 100;
            }
        }

        if (showDebugVisualization && showInGameView)
        {
            DrawRuntimeDebug(whiskerOrigin);
        }
    }

    private float ResolveWhiskerCollisions(Camera camera, Transform target, Vector3 origin, Quaternion rotation, float targetDist)
    {
        ComputeWhiskerExtents(camera, out float halfWidth, out float halfHeight);
        lastHalfWidth = halfWidth;
        lastHalfHeight = halfHeight;

        BuildWhiskersList(halfWidth, halfHeight);

        Vector3 boomDir = rotation * Vector3.back;
        float minSafeDistance = targetDist;

        for (int i = 0; i < activeWhiskers.Count; i++)
        {
            CameraWhisker whisker = activeWhiskers[i];
            whisker.origin = origin;

            Vector3 localWhiskerPos = new Vector3(whisker.localOffset.x, whisker.localOffset.y, -targetDist);
            whisker.target = origin + (rotation * localWhiskerPos);

            Vector3 toTarget = whisker.target - origin;
            whisker.maxDistance = toTarget.magnitude;
            whisker.direction = whisker.maxDistance > 0.0001f ? toTarget / whisker.maxDistance : boomDir;

            whisker.hasHit = false;
            whisker.safeBoomDistance = targetDist;

            if (whisker.maxDistance > 0.0001f)
            {
                int hitCount = Physics.RaycastNonAlloc(
                    whisker.origin,
                    whisker.direction,
                    s_HitBuffer,
                    whisker.maxDistance,
                    collisionLayers,
                    triggerInteraction);

                RaycastHit closestHit = default;
                float closestHitDist = float.MaxValue;
                bool foundValidHit = false;

                for (int h = 0; h < hitCount; h++)
                {
                    RaycastHit candidate = s_HitBuffer[h];
                    if (candidate.collider == null) continue;

                    if (target != null && (candidate.collider.transform == target || candidate.collider.transform.IsChildOf(target)))
                    {
                        continue;
                    }

                    if (candidate.distance < closestHitDist)
                    {
                        closestHitDist = candidate.distance;
                        closestHit = candidate;
                        foundValidHit = true;
                    }
                }

                if (foundValidHit)
                {
                    whisker.hasHit = true;
                    whisker.hit = closestHit;

                    float cosTheta = Vector3.Dot(whisker.direction, boomDir);
                    cosTheta = Mathf.Max(cosTheta, 0.001f);

                    float hitBoomDist = closestHit.distance * cosTheta;
                    float safeDist = Mathf.Max(hitBoomDist - collisionMargin, minDistance);

                    whisker.safeBoomDistance = safeDist;
                    if (safeDist < minSafeDistance)
                    {
                        minSafeDistance = safeDist;
                    }
                }
            }

            activeWhiskers[i] = whisker;
        }

        return Mathf.Clamp(minSafeDistance, minDistance, targetDist);
    }

    private void ComputeWhiskerExtents(Camera camera, out float halfWidth, out float halfHeight)
    {
        halfHeight = whiskerRadius;
        halfWidth = whiskerRadius;

        if (useFrustumDimensions && camera != null)
        {
            float nearClip = Mathf.Max(camera.nearClipPlane, 0.15f);
            float fovRad = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float frustumH = Mathf.Tan(fovRad) * nearClip;
            float frustumW = frustumH * camera.aspect;

            halfHeight = Mathf.Max(frustumH + collisionMargin, whiskerRadius * 0.75f);
            halfWidth = Mathf.Max(frustumW + collisionMargin, whiskerRadius);
        }
    }

    private void BuildWhiskersList(float halfW, float halfH)
    {
        activeWhiskers.Clear();

        activeWhiskers.Add(new CameraWhisker { name = "Center", localOffset = Vector3.zero });

        activeWhiskers.Add(new CameraWhisker { name = "Top-Left", localOffset = new Vector3(-halfW, halfH, 0f) });
        activeWhiskers.Add(new CameraWhisker { name = "Top-Right", localOffset = new Vector3(halfW, halfH, 0f) });
        activeWhiskers.Add(new CameraWhisker { name = "Bottom-Left", localOffset = new Vector3(-halfW, -halfH, 0f) });
        activeWhiskers.Add(new CameraWhisker { name = "Bottom-Right", localOffset = new Vector3(halfW, -halfH, 0f) });

        if (includeEdgeWhiskers)
        {
            activeWhiskers.Add(new CameraWhisker { name = "Top", localOffset = new Vector3(0f, halfH, 0f) });
            activeWhiskers.Add(new CameraWhisker { name = "Bottom", localOffset = new Vector3(0f, -halfH, 0f) });
            activeWhiskers.Add(new CameraWhisker { name = "Left", localOffset = new Vector3(-halfW, 0f, 0f) });
            activeWhiskers.Add(new CameraWhisker { name = "Right", localOffset = new Vector3(halfW, 0f, 0f) });
        }
    }

    private void DrawRuntimeDebug(Vector3 origin)
    {
        for (int i = 0; i < activeWhiskers.Count; i++)
        {
            CameraWhisker w = activeWhiskers[i];
            if (w.hasHit)
            {
                Debug.DrawLine(w.origin, w.hit.point, hitWhiskerColor);
                Debug.DrawRay(w.hit.point, w.hit.normal * 0.25f, Color.white);
                Debug.DrawLine(w.hit.point, w.target, penetrationWhiskerColor);
            }
            else
            {
                Debug.DrawLine(w.origin, w.target, clearWhiskerColor);
            }
        }

        Debug.DrawLine(origin, lastResolvedPosition, resolvedBoomColor);

        Vector3 camRight = lastResolvedRotation * Vector3.right * lastHalfWidth;
        Vector3 camUp = lastResolvedRotation * Vector3.up * lastHalfHeight;
        Vector3 pTL = lastResolvedPosition - camRight + camUp;
        Vector3 pTR = lastResolvedPosition + camRight + camUp;
        Vector3 pBR = lastResolvedPosition + camRight - camUp;
        Vector3 pBL = lastResolvedPosition - camRight - camUp;

        Debug.DrawLine(pTL, pTR, cameraVolumeColor);
        Debug.DrawLine(pTR, pBR, cameraVolumeColor);
        Debug.DrawLine(pBR, pBL, cameraVolumeColor);
        Debug.DrawLine(pBL, pTL, cameraVolumeColor);
    }

    public override void onDrawGizmos(Camera camera, Transform target)
    {
        base.onDrawGizmos(camera, target);

        if (!showDebugVisualization || !showGizmos) return;

        Vector3 pivot = (currentPivot != Vector3.zero)
            ? currentPivot
            : (target != null ? target.position + Vector3.up * targetHeight : Vector3.zero);

        Gizmos.color = resolvedBoomColor;
        Gizmos.DrawWireSphere(pivot, 0.08f);

        if (activeWhiskers != null && activeWhiskers.Count > 0)
        {
            for (int i = 0; i < activeWhiskers.Count; i++)
            {
                CameraWhisker w = activeWhiskers[i];
                if (w.hasHit)
                {
                    Gizmos.color = hitWhiskerColor;
                    Gizmos.DrawLine(w.origin, w.hit.point);
                    Gizmos.DrawWireSphere(w.hit.point, 0.04f);

                    Gizmos.color = Color.white;
                    Gizmos.DrawRay(w.hit.point, w.hit.normal * 0.3f);

                    Gizmos.color = penetrationWhiskerColor;
                    Gizmos.DrawLine(w.hit.point, w.target);
                }
                else
                {
                    Gizmos.color = clearWhiskerColor;
                    Gizmos.DrawLine(w.origin, w.target);
                    Gizmos.DrawWireSphere(w.target, 0.02f);
                }
            }
        }
        else if (target != null)
        {
            Quaternion previewRot = Quaternion.Euler(defaultPitch, target.eulerAngles.y, 0f);
            ComputeWhiskerExtents(camera, out float previewW, out float previewH);
            BuildWhiskersList(previewW, previewH);

            for (int i = 0; i < activeWhiskers.Count; i++)
            {
                CameraWhisker w = activeWhiskers[i];
                Vector3 previewTarget = pivot + (previewRot * new Vector3(w.localOffset.x, w.localOffset.y, -distance));
                Gizmos.color = clearWhiskerColor;
                Gizmos.DrawLine(pivot, previewTarget);
                Gizmos.DrawWireSphere(previewTarget, 0.02f);
            }
        }

        Vector3 camPos = (camera != null && lastResolvedPosition != Vector3.zero)
            ? lastResolvedPosition
            : (pivot + Quaternion.Euler(defaultPitch, target != null ? target.eulerAngles.y : 0f, 0f) * Vector3.back * distance);

        Gizmos.color = resolvedBoomColor;
        Gizmos.DrawLine(pivot, camPos);

        Gizmos.color = cameraVolumeColor;
        Gizmos.DrawWireSphere(camPos, collisionMargin);
    }
}
