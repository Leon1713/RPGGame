using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class L1PlayerRespawn : MonoBehaviour
{
    public Transform startPoint;
    public float reloadDelay = 2f;

    [TextArea] public string deathMessage = "You were defeated...";

    HealthComponent health;
    bool dead;

    public Vector3 Checkpoint { get; private set; }

    void Awake()
    {
        health = GetComponent<HealthComponent>();

        // Auto-find spawn point if not assigned
        if (startPoint == null)
        {
            var spawn = GameObject.FindWithTag("PlayerSpawn");
            if (spawn != null) startPoint = spawn.transform;
        }
        Checkpoint = startPoint != null ? startPoint.position : transform.position;
    }

    void OnEnable()  { if (health != null) health.onDeath += OnDeath; }
    void OnDisable() { if (health != null) health.onDeath -= OnDeath; }

    // Called externally (e.g. by a CheckpointTrigger) — remembered for future use
    public void SetCheckpoint(Vector3 position)
    {
        Checkpoint = position;
        ShowMessage("Checkpoint reached.", 2f);
    }

    void OnDeath()
    {
        if (dead) return;
        dead = true;
        ShowMessage(deathMessage, reloadDelay);
        StartCoroutine(ReloadScene());
    }

    IEnumerator ReloadScene()
    {
        yield return new WaitForSeconds(reloadDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    static void ShowMessage(string msg, float duration)
    {
        if (Zone1HUD.Instance != null)        Zone1HUD.ShowToast(msg, duration);
        else if (Level2HUD.Instance != null)  Level2HUD.Show(msg, duration);
        else                                  Debug.Log("[L1PlayerRespawn] " + msg);
    }
}