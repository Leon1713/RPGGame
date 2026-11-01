using UnityEngine;

// Owns character facing. Input and camera systems supply intent, not rotation.
public class OrientationController : MonoBehaviour
{
    public OrientationProvider orientationProvider;
    public GameObject target;

    private bool isUseRigidbodyRotation;
    public bool isRotateWithAim;

    private Rigidbody rb = null;
    private Vector3 movementDirection;
    private Transform lockOnTarget;
    private float lockOnRotationSpeed;
    private Transform movementReference;
    private bool useWorldMovementAxes = true;

    private Transform RotationTarget => target != null ? target.transform : transform;

    private void Awake()
    {
        if (target.TryGetComponent<Rigidbody>(out Rigidbody rbb))
        {
            rb = rbb;
            isUseRigidbodyRotation = true;
        }
        else
        {
            isUseRigidbodyRotation = false;
        }
    }

    private void LateUpdate()
    {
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

        if(isUseRigidbodyRotation && rb != null)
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
