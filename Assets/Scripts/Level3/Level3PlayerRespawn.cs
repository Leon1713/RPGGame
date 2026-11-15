using System.Collections;
using UnityEngine;

/// <summary>
/// Attach to the Player in Level 3.
/// Respawns the player at the last checkpoint (or initial start position) when:
/// 1) Health reaches <= 0 (e.g., from lava burning or enemy attacks), or
/// 2) Player falls below fallYThreshold.
/// Restores full health and clears active status effects on respawn.
/// </summary>
public class Level3PlayerRespawn : MonoBehaviour
{
    [Header("Spawn & Threshold")]
    [Tooltip("Optional initial spawn point. If empty, uses the player's starting position.")]
    public Transform startPoint;
    [Tooltip("If the player's Y position drops below this value, they respawn immediately.")]
    public float fallYThreshold = -10f;
    [Tooltip("Delay in seconds before respawning after health reaches 0.")]
    public float deathRespawnDelay = 1.5f;

    private HealthComponent health;
    private Rigidbody rb;
    private TagSystem tags;
    private LocomotionController motor;
    private Vector3 checkpoint;
    private bool isRespawning;

    public Vector3 Checkpoint => checkpoint;

    private void Awake()
    {
        health = GetComponent<HealthComponent>();
        rb = GetComponent<Rigidbody>();
        tags = GetComponent<TagSystem>();
        motor = GetComponent<LocomotionController>();

        checkpoint = startPoint != null ? startPoint.position : transform.position;
    }

    private void OnEnable()
    {
        if (health != null)
            health.onDeath += HandleDeath;
    }

    private void OnDisable()
    {
        if (health != null)
            health.onDeath -= HandleDeath;
    }

    private void Update()
    {
        if (isRespawning)
            return;

        if (transform.position.y < fallYThreshold)
        {
            RespawnNow();
        }
    }

    public void SetCheckpoint(Vector3 position)
    {
        checkpoint = position;
    }

    private void HandleDeath()
    {
        if (isRespawning)
            return;

        StartCoroutine(DeathRespawnRoutine());
    }

    private IEnumerator DeathRespawnRoutine()
    {
        isRespawning = true;

        if (deathRespawnDelay > 0f)
            yield return new WaitForSeconds(deathRespawnDelay);

        RespawnNow();
        isRespawning = false;
    }

    public void RespawnNow()
    {
        ClearStatusEffects();

        if (health != null)
            health.ResetHealth();

        Teleport(checkpoint);
    }

    private void ClearStatusEffects()
    {
        if (tags == null)
            return;

        tags.removeStack(GameplayTags.StatusEffect.burning);
        tags.removeStack(GameplayTags.StatusEffect.frozen);
        tags.removeStack(GameplayTags.StatusEffect.stunned);
        tags.removeStack(GameplayTags.State.hitStun);
        tags.removeStack(GameplayTags.State.hit);
        tags.removeStack(GameplayTags.State.hit_anim);
        tags.removeStack(GameplayTags.Locked.movementLock);
        tags.removeStack(GameplayTags.State.dead);
    }

    public void Teleport(Vector3 pos)
    {
        Vector3 targetPos = pos + Vector3.up * 0.5f;

        if (motor != null)
            motor.setMoveDir(Vector3.zero);

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = targetPos;
        }

        transform.position = targetPos;
    }
}
