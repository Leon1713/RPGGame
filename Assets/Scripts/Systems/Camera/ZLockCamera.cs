using UnityEngine;

public class ZLockCamera : MonoBehaviour
{
    [Header("Tracking Targets")]
    public Transform player;       // Drag your Player GameObject here
    public Transform enemy;        // Drag your Enemy GameObject here

    [Header("Camera Positioning")]
    public Vector3 freeOffset = new Vector3(0, 3, -5); // Default camera position behind player
    public float smoothSpeed = 10f;
    public KeyCode lockKey = KeyCode.Mouse2;           // Middle Click to lock on

    private bool isLockedOn = false;
    private OrientationController orientationController;

    void Start()
    {
        if (player != null)
            orientationController = player.GetComponent<OrientationController>();
    }

    void Update()
    {
        // Toggle lock state on button click
        if (Input.GetKeyDown(lockKey))
        {
            isLockedOn = !isLockedOn;
        }

        if (orientationController != null)
            orientationController.setLockOnTarget(isLockedOn ? enemy : null, smoothSpeed);
    }

    void OnDisable()
    {
        if (orientationController != null)
            orientationController.setLockOnTarget(null);
    }

    void LateUpdate()
    {
        if (player == null) return;

        if (isLockedOn && enemy != null)
        {
            HandleLockedCamera();
        }
        else
        {
            HandleFreeCamera();
        }
    }

    void HandleFreeCamera()
    {
        // Standard Behavior: Follow smoothly right behind the player's position
        Vector3 targetPosition = player.position + player.TransformDirection(freeOffset);
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);

        // Keep looking straight forward matching player rotation
        transform.rotation = Quaternion.Lerp(transform.rotation, player.rotation, smoothSpeed * Time.deltaTime);
    }

    void HandleLockedCamera()
    {
        // 1. Position camera perfectly behind the player relative to the enemy
        Vector3 directionFromEnemy = (player.position - enemy.position).normalized;

        // Push the camera back and slightly up along that line of sight
        Vector3 targetPosition = player.position + (directionFromEnemy * Mathf.Abs(freeOffset.z)) + new Vector3(0, freeOffset.y, 0);
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);

        // 2. Direct the camera to stare at the enemy
        transform.LookAt(enemy.position);

    }
}
