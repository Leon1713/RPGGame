using UnityEngine;

/// <summary>
/// Procedural mouse-look and upper-body aim controller tailored for Character_Animated (Rogue rig).
/// Distributes axial spine twist across Hips -> Abdomen -> Torso -> Neck -> Head in bone-local space
/// while smoothly turning the root body so no mesh (including Rogue.001 waist/belt) ever warps.
/// </summary>
public class ProceduralCharacterAim : MonoBehaviour
{
    [Header("Aim Source")]
    [Tooltip("Optional: Reads lookAtDirection if assigned. Otherwise raycasts directly from the active Camera to the mouse cursor.")]
    public OrientationProvider orientationProvider;

    [Tooltip("Camera used for mouse-plane raycasting when OrientationProvider is not driving aim.")]
    public Camera aimCamera;

    [Header("Spine Chain Bones (Auto-Detected on Reset/Awake)")]
    public Transform hipsBone;
    public Transform abdomenBone;
    public Transform torsoBone;
    public Transform neckBone;
    public Transform headBone;

    [Header("Axial Spine Distribution (Must sum to ~1.0)")]
    [Tooltip("Keep Hips & Abdomen weights moderate so Rogue.001 (belt/waist mesh) never stretches.")]
    [Range(0f, 0.5f)] public float hipsWeight = 0.10f;
    [Range(0f, 0.5f)] public float abdomenWeight = 0.20f;
    [Range(0f, 0.5f)] public float torsoWeight = 0.30f;
    [Range(0f, 0.5f)] public float neckWeight = 0.15f;
    [Range(0f, 0.5f)] public float headWeight = 0.25f;

    [Header("Natural Motion & Anti-Warp Limits")]
    [Tooltip("Maximum total twist angle (degrees) across the entire spine chain before the root body must carry the turn.")]
    [Range(15f, 75f)] public float maxTotalSpineTwist = 45f;

    [Tooltip("Angle deadzone within which only the upper body/head turns before the feet/root begin pivoting.")]
    [Range(0f, 45f)] public float bodyTurnDeadzone = 15f;

    [Tooltip("How fast the upper-body spine tracks the mouse cursor.")]
    public float spineSmoothTime = 0.06f;

    [Tooltip("How smoothly the lower body / root turns to catch up with the mouse aim.")]
    public float rootTurnSpeed = 8f;

    [Tooltip("Compensates for the model's authored rest-pose torso yaw offset if needed.")]
    public float restPoseYawOffset = 0f;

    [Header("Debug Visualization")]
    public bool showDebugRays = true;

    private Animator animator;
    private Rigidbody rb;

    private Quaternion hipsBindRot;
    private Quaternion abdomenBindRot;
    private Quaternion torsoBindRot;
    private Quaternion neckBindRot;
    private Quaternion headBindRot;
    private bool bindPoseCached;

    private float currentSpineTwist;
    private float spineTwistVelocity;
    private Vector3 currentAimDirection = Vector3.forward;

    private void Reset()
    {
        AutoFindBones();
    }

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody>();
        if (aimCamera == null) aimCamera = Camera.main;

        AutoFindBones();
        CacheBindPose();
    }

    public void AutoFindBones()
    {
        if (hipsBone == null)
            hipsBone = transform.Find("CharacterArmature/Root/Body/Hips");
        if (abdomenBone == null)
            abdomenBone = transform.Find("CharacterArmature/Root/Body/Hips/Abdomen");
        if (torsoBone == null)
            torsoBone = transform.Find("CharacterArmature/Root/Body/Hips/Abdomen/Torso");
        if (neckBone == null)
            neckBone = transform.Find("CharacterArmature/Root/Body/Hips/Abdomen/Torso/Neck");
        if (headBone == null)
            headBone = transform.Find("CharacterArmature/Root/Body/Hips/Abdomen/Torso/Neck/Head");
    }

    private void CacheBindPose()
    {
        if (hipsBone != null) hipsBindRot = hipsBone.localRotation;
        if (abdomenBone != null) abdomenBindRot = abdomenBone.localRotation;
        if (torsoBone != null) torsoBindRot = torsoBone.localRotation;
        if (neckBone != null) neckBindRot = neckBone.localRotation;
        if (headBone != null) headBindRot = headBone.localRotation;
        bindPoseCached = true;
    }

    private void LateUpdate()
    {
        if (!bindPoseCached) CacheBindPose();

        // 1. If no Animator is actively overwriting bone poses each frame, restore bind pose first
        //    so procedural rotations never accumulate across frames.
        bool animatorDriving = animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;
        if (!animatorDriving)
        {
            if (hipsBone != null) hipsBone.localRotation = hipsBindRot;
            if (abdomenBone != null) abdomenBone.localRotation = abdomenBindRot;
            if (torsoBone != null) torsoBone.localRotation = torsoBindRot;
            if (neckBone != null) neckBone.localRotation = neckBindRot;
            if (headBone != null) headBone.localRotation = headBindRot;
        }

        // 2. Resolve horizontal aim direction toward the mouse
        Vector3 aimDir = ResolveAimDirection();
        if (aimDir.sqrMagnitude < 0.0001f) return;
        currentAimDirection = aimDir.normalized;

        // 3. Compute angle between character root forward and target mouse direction
        Vector3 rootForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (rootForward.sqrMagnitude < 0.0001f) rootForward = Vector3.forward;

        float angleToMouse = Vector3.SignedAngle(rootForward, currentAimDirection, Vector3.up) + restPoseYawOffset;

        // 4. Smoothly rotate the root body when mouse exceeds the comfort deadzone
        if (Mathf.Abs(angleToMouse) > bodyTurnDeadzone)
        {
            Quaternion targetRootRot = Quaternion.LookRotation(currentAimDirection, Vector3.up);
            Quaternion newRootRot = Quaternion.Slerp(transform.rotation, targetRootRot, rootTurnSpeed * Time.deltaTime);

            if (rb != null && !rb.isKinematic)
            {
                transform.rotation = newRootRot;
            }
            else
            {
                transform.rotation = newRootRot;
            }

            // Recompute remaining angle after root step so the spine seamlessly bridges the difference
            rootForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            angleToMouse = Vector3.SignedAngle(rootForward, currentAimDirection, Vector3.up) + restPoseYawOffset;
        }

        // 5. Clamp total spine twist to anatomical limits and smooth it
        float targetTwist = Mathf.Clamp(angleToMouse, -maxTotalSpineTwist, maxTotalSpineTwist);
        currentSpineTwist = Mathf.SmoothDampAngle(currentSpineTwist, targetTwist, ref spineTwistVelocity, spineSmoothTime);

        // 6. Apply axial rotation around each bone's LOCAL Y-axis (longitudinal spine axis).
        //    Because each bone is a child of the previous bone, rotations accumulate naturally up the chain.
        ApplyAxialTwist(hipsBone, currentSpineTwist * hipsWeight);
        ApplyAxialTwist(abdomenBone, currentSpineTwist * abdomenWeight);
        ApplyAxialTwist(torsoBone, currentSpineTwist * torsoWeight);
        ApplyAxialTwist(neckBone, currentSpineTwist * neckWeight);
        ApplyAxialTwist(headBone, currentSpineTwist * headWeight);

        if (showDebugRays)
        {
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            Debug.DrawRay(origin, rootForward * 2f, Color.cyan);
            Debug.DrawRay(origin, currentAimDirection * 2.5f, Color.green);
        }
    }

    private static void ApplyAxialTwist(Transform bone, float localYawDegrees)
    {
        if (bone == null || Mathf.Abs(localYawDegrees) < 0.001f) return;

        // Post-multiplying in local space rotates strictly around the bone's own Y (spine) axis,
        // preserving its pitched bind pose without introducing roll or shoulder shear.
        bone.localRotation = bone.localRotation * Quaternion.Euler(0f, localYawDegrees, 0f);
    }

    private Vector3 ResolveAimDirection()
    {
        if (orientationProvider != null && orientationProvider.lookAtDirection.sqrMagnitude > 0.001f)
        {
            return Vector3.ProjectOnPlane(orientationProvider.lookAtDirection, Vector3.up);
        }

        if (aimCamera == null) aimCamera = Camera.main;
        if (aimCamera != null)
        {
            Ray ray = aimCamera.ScreenPointToRay(Input.mousePosition);
            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y + 1.0f, 0f));
            if (groundPlane.Raycast(ray, out float enter) && enter > 0f)
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 dir = hitPoint - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                {
                    return dir.normalized;
                }
            }
        }

        return Vector3.ProjectOnPlane(transform.forward, Vector3.up);
    }
}
