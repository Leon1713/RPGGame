using UnityEngine;

/// <summary>Trigger that saves the player's respawn point.</summary>
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Where the player reappears. Empty = this object's position")]
    public Transform spawnPoint;
    public string message = "Checkpoint";
    bool used;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        PlayerRespawn r = other.GetComponentInParent<PlayerRespawn>();
        if (r == null) return;
        Vector3 p = spawnPoint != null ? spawnPoint.position : transform.position;
        p.y = Mathf.Max(p.y, 0.5f);
        r.SetCheckpoint(p);
        if (!used && !string.IsNullOrEmpty(message)) Level2HUD.Show(message, 1.5f);
        used = true;
    }
}
