using UnityEngine;

// Owns character facing. Input and camera systems supply intent, not rotation.
public class OrientationController : MonoBehaviour
{
    public OrientationProvider orientationProvider;
    public GameObject target;

    private bool isUseRigidbodyRotation;
    public bool isRotateWithAim;

    [Header("Range Weapon IK Orientation")]
    [Tooltip("Optional explicit aim target transform. Falls back to orientationProvider if unassigned.")]
    public Transform aimTransform;
    [Tooltip("Maximum angle (degrees) before the body rotates to follow aim when a range weapon is equipped.")]
    public float maxRotate;
    [Tooltip("Lerp factor used when rotating toward lookRotation in range weapon mode.")]
    public float ikRotationLerp = 0.2f;
    [Tooltip("Gameplay tag representing an equipped range weapon.")]
    public string rangeWeaponTag = GameplayTags.Weapon.range;
    public float angle;
    public Animator animator;

    private Rigidbody rb = null;
    private TagSystem tagSystem = null;
    private Quaternion lookRotation = Quaternion.identity;
    private Vector3 movementDirection;
    private Transform lockOnTarget;
    private float lockOnRotationSpeed;
    private Transform movementReference;
    private bool useWorldMovementAxes = true;

    private Transform RotationTarget => target != null ? target.transform : transform;

    private void Awake()
    {
        Transform rotTarget = RotationTarget;
        if (rotTarget.TryGetComponent<Rigidbody>(out Rigidbody rbb))
        {
            rb = rbb;
            isUseRigidbodyRotation = true;
        }
        else
        {
            isUseRigidbodyRotation = false;
        }

        if (!rotTarget.TryGetComponent<TagSystem>(out tagSystem))
        {
            TryGetComponent<TagSystem>(out tagSystem);
        }

        lookRotation = Quaternion.identity;
    }

    private bool IsRangeWeaponEquipped()
    {
        if (tagSystem == null) return false;
        return tagSystem.has(rangeWeaponTag) || tagSystem.has(GameplayTags.Weapon.ranged);
    }

    private void LateUpdate()
    {
        if (tagSystem.has(GameplayTags.State.dead))
            return;
        if (IsRangeWeaponEquipped())
        {
            UpdateRangeIKOrientation();
            return;
        }

        Vector3 facingDirection;
        if (lockOnTarget != null)
        {
            facingDirection = lockOnTarget.position - RotationTarget.position;
        }
        else if (isRotateWithAim)
        {
            if (orientationProvider == null) return;
            facingDirection = orientationProvider.lookAtDirection;
        }
        else
        {
            facingDirection = movementDirection;
        }

        facingDirection = Vector3.ProjectOnPlane(facingDirection, Vector3.up);
        if (facingDirection.sqrMagnitude <= 0.001f) return;

        Quaternion rotation = Quaternion.LookRotation(facingDirection);
        if (lockOnTarget != null)
        {
            rotation = Quaternion.Slerp(RotationTarget.rotation, rotation,
                lockOnRotationSpeed * Time.deltaTime);
        }

        ApplyRotation(rotation);
    }

    private void UpdateRangeIKOrientation()
    {
        Vector3 aimDir = Vector3.zero;
        if (aimTransform != null)
        {
            aimDir = aimTransform.position - RotationTarget.position;
        }
        else if (orientationProvider != null)
        {
            aimDir = orientationProvider.lookAtDirection;
        }

        aimDir = Vector3.ProjectOnPlane(aimDir, Vector3.up);
        if (aimDir.sqrMagnitude <= 0.001f) return;

        angle = Vector3.SignedAngle(RotationTarget.forward, aimDir, Vector3.up);
        if (Mathf.Abs(angle) > maxRotate && movementDirection.magnitude < 0.1f)
        {
            if (movementDirection == Vector3.zero)
            lookRotation = Quaternion.LookRotation(aimDir);
        }
        else if(movementDirection.magnitude > 0.1f)
        {
            Vector3 flattenMove = Vector3.ProjectOnPlane(movementDirection, Vector3.up);
            angle = Vector3.SignedAngle(movementDirection, aimDir, Vector3.up);
            if (Mathf.Abs(angle) > maxRotate)
            {
                if(Vector3.Dot(flattenMove, aimDir) < -0.1f)
                {
                    lookRotation = Quaternion.LookRotation(-flattenMove.normalized);
                    animator.SetFloat("moveSpeed", -1f);
                }
            }
            else
            {
                lookRotation = Quaternion.LookRotation(flattenMove.normalized);
                animator.SetFloat("moveSpeed", 1f);
            }
        }

        if (Quaternion.Angle(RotationTarget.rotation, lookRotation) > 0.1f)
        {
            Quaternion nextRotation = Quaternion.Lerp(RotationTarget.rotation, lookRotation, ikRotationLerp);
            ApplyRotation(nextRotation);
        }

        Debug.DrawRay(RotationTarget.position, RotationTarget.forward * 10f, Color.white);
        Debug.DrawRay(RotationTarget.position, aimDir, Color.red);
    }

    private void ApplyRotation(Quaternion rotation)
    {
        if (isUseRigidbodyRotation && rb != null)
        {
            rb.MoveRotation(rotation);
        }
        else
        {
            RotationTarget.rotation = rotation;
        }
    }

    public void setMovementDirection(Vector3 direction)
    {
        movementDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
    }

    public void setLockOnTarget(Transform lockTarget, float rotationSpeed = 10f)
    {
        lockOnTarget = lockTarget;
        lockOnRotationSpeed = Mathf.Max(0f, rotationSpeed);
    }

    public Vector3 getForward()
    {
        if (useWorldMovementAxes || movementReference == null)
            return Vector3.forward;

        Vector3 direction = Vector3.ProjectOnPlane(movementReference.forward, Vector3.up);
        // A vertical camera has no horizontal forward; derive it from camera right.
        if (direction.sqrMagnitude <= 0.001f)
            direction = Vector3.Cross(movementReference.right, Vector3.up);
        return direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
    }

    public void setMovementReference(Transform reference, bool worldRelative)
    {
        movementReference = reference;
        useWorldMovementAxes = worldRelative;
    }

    public Vector3 getRight()
    {
        return Vector3.Cross(Vector3.up, getForward());
    }

}
