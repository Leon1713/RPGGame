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
        Vector3 p = spawnPoint != null ? spawnPoint.position : transform.position;
        p.y = Mathf.Max(p.y, 0.5f);

        PlayerRespawn r = other.GetComponentInParent<PlayerRespawn>();
        Level3PlayerRespawn r3 = other.GetComponentInParent<Level3PlayerRespawn>();
        if (r == null && r3 == null) return;

        if (r != null) r.SetCheckpoint(p);
        if (r3 != null) r3.SetCheckpoint(p);

        if (!used && !string.IsNullOrEmpty(message)) Level2HUD.Show(message, 1.5f);
        used = true;
    }
}
