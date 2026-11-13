using UnityEngine;

public class TrapDoor : MonoBehaviour
{
    public Transform zone2SpawnPoint;
    public float interactRange = 3f;
    public CameraController cameraController;   // drag your CameraController here
    public Level1Manager l1Man;

    Transform player;
    bool teleported;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        // Auto-find camera controller if not assigned
        if (cameraController == null)
            cameraController = FindFirstObjectByType<CameraController>();
    }

    void Update()
    {
        if (teleported || player == null) return;

        float d = Vector3.Distance(transform.position, player.position);
        bool inRange = d <= interactRange;

        if (inRange) Zone1HUD.ShowInteractHint();
        else         Zone1HUD.HideInteractHint();

        if (inRange && Input.GetKeyDown(KeyCode.F))
        {
            Zone1HUD.OnInteractUsed();
            Zone1HUD.HideInteractHint();
            TeleportPlayer();
            l1Man.OnTrapDoorEntered();
        }
    }

    void TeleportPlayer()
    {
        teleported = true;

        Zone1HUD.HideInteractHint();
        Zone1HUD.OnInteractUsed();

        Vector3 newPos = zone2SpawnPoint.position + Vector3.up * 0.5f;

        var rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = newPos;
        }

        player.position = newPos;
        player.rotation = Quaternion.identity;

        if (cameraController != null)
            cameraController.switchCamera(cameraController.currentCameraIndex);

        // Extra safety: clear the hint text after 1 frame
        Invoke(nameof(ClearHint), 0.1f);
    }

    void ClearHint()
    {
        Zone1HUD.HideInteractHint();
    }
}

