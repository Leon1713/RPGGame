using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Put on the player. Remembers the last checkpoint, handles falling in the lake and death (reloads the level).
/// </summary>
public class PlayerRespawn : MonoBehaviour
{
    public Transform startPoint;
    public float reloadDelay = 2f;
    [TextArea] public string waterMessage = "Brrr! The lake is freezing. Back to the last checkpoint.";
    [TextArea] public string deathMessage = "You were defeated...";

    HealthComponent health;
    Rigidbody rb;
    Vector3 checkpoint;
    float lastFallTime = -10f;
    bool dead;

    public Vector3 Checkpoint { get { return checkpoint; } }

    void Awake()
    {
        health = GetComponent<HealthComponent>();
        rb = GetComponent<Rigidbody>();
        checkpoint = startPoint != null ? startPoint.position : transform.position;
    }

    void OnEnable() { if (health != null) health.onDeath += OnDeath; }
    void OnDisable() { if (health != null) health.onDeath -= OnDeath; }

    public void SetCheckpoint(Vector3 position) { checkpoint = position; }

    public void FellInWater(float damage)
    {
        if (dead || Time.time - lastFallTime < 0.5f) return;
        lastFallTime = Time.time;

        if (health != null && damage > 0f)
            health.TakeDamage(new DamageData(damage, GameplayTags.Element.none, null));
        if (dead) return;

        Level2HUD.Show(waterMessage, 2.5f);
        Teleport(checkpoint);
    }

    public void Teleport(Vector3 pos)
    {
        pos += Vector3.up * 0.5f;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = pos;
        }
        transform.position = pos;
    }

    void OnDeath()
    {
        if (dead) return;
        dead = true;
        Level2HUD.Show(deathMessage, reloadDelay);
        StartCoroutine(Reload());
    }

    IEnumerator Reload()
    {
        yield return new WaitForSeconds(reloadDelay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
