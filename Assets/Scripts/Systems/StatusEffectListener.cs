using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(TagSystem))]
[RequireComponent(typeof(HealthComponent))]
public class StatusEffectListener : MonoBehaviour
{
    [Header("Burning Settings")]
    [SerializeField] private float burnDuration = 4.0f;
    [SerializeField] private float burnTickInterval = 1.0f;
    [SerializeField] private float burnTickDamage = 5.0f;

    [Header("Crowd Control Durations")]
    [SerializeField] private float freezeDuration = 3.0f;
    [SerializeField] private float stunDuration = 2.0f;

    [Header("Thunder Chain Settings")]
    [SerializeField] private float thunderChainRadius = 4.0f;
    [SerializeField] private float thunderChainDamage = 0f;
    [SerializeField] private LayerMask enemyLayerMask = ~0;

    [SerializeField]
    private float hitStunDuration = 0.5f; // Duration of hit stun when taking damage

    private TagSystem tags;
    private HealthComponent health;
    private readonly Dictionary<string, Coroutine> activeRoutines = new Dictionary<string, Coroutine>();

    public Action<string> onStatusTick;
    public Action<string> onHitStun;
    public Action<IReadOnlyList<Transform>> onThunderChained;

    private void Awake()
    {
        tags = GetComponent<TagSystem>();
        health = GetComponent<HealthComponent>();
        enemyLayerMask = LayerMask.GetMask("Enemy");
    }

    private void OnEnable()
    {
        tags.onTagAdded += HandleTagAdded;
        tags.onTagIncrement += HandleTagIncremented;
        tags.onTagRemoved += HandleTagRemoved;
    }

    private void OnDisable()
    {
        if (tags != null)
        {
            tags.onTagAdded -= HandleTagAdded;
            tags.onTagIncrement -= HandleTagIncremented;
            tags.onTagRemoved -= HandleTagRemoved;

            if (activeRoutines.ContainsKey(GameplayTags.StatusEffect.frozen))
            {
                tags.remove(GameplayTags.Locked.movementLock);
            }
            if (activeRoutines.ContainsKey(GameplayTags.StatusEffect.stunned))
            {
                tags.remove(GameplayTags.Locked.movementLock);
            }
        }
        StopAllCoroutines();
        activeRoutines.Clear();
    }

    private void HandleTagAdded(string tag)
    {
        switch (tag)
        {
            case GameplayTags.StatusEffect.burning:
                StartEffectRoutine(tag, BurningRoutine());
                break;

            case GameplayTags.StatusEffect.frozen:
                tags.add(GameplayTags.Locked.movementLock);
                StartEffectRoutine(tag, TimedTagRoutine(tag, freezeDuration));
                break;

            case GameplayTags.StatusEffect.stunned:
                tags.add(GameplayTags.Locked.movementLock);
                StartEffectRoutine(tag, TimedTagRoutine(tag, stunDuration));
                break;

            case GameplayTags.StatusEffect.thunder_chain_source:
                ChainThunderToNearby();
                tags.removeStack(GameplayTags.StatusEffect.thunder_chain_source);
                break;
            case GameplayTags.State.hitStun:
                StartEffectRoutine(tag, TimedTagRoutine(tag, hitStunDuration));
                break;
        }
    }
    private void HandleTagIncremented(string tag)
    {
        // Refresh duration when re-applied
        switch (tag)
        {
            case GameplayTags.StatusEffect.burning:
                StartEffectRoutine(tag, BurningRoutine());
                break;

            case GameplayTags.StatusEffect.frozen:
                StartEffectRoutine(tag, TimedTagRoutine(tag, freezeDuration));
                break;

            case GameplayTags.StatusEffect.stunned:
                StartEffectRoutine(tag, TimedTagRoutine(tag, stunDuration));
                break;

            case GameplayTags.StatusEffect.thunder_chain_source:
                ChainThunderToNearby();
                tags.removeStack(GameplayTags.StatusEffect.thunder_chain_source);
                break;
        }
    }

    private void HandleTagRemoved(string tag)
    {
        if (tag == GameplayTags.StatusEffect.frozen || tag == GameplayTags.StatusEffect.stunned)
        {
            tags.remove(GameplayTags.Locked.movementLock);
        }

        if (activeRoutines.TryGetValue(tag, out Coroutine routine))
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }
            activeRoutines.Remove(tag);
        }
    }

    private void ChainThunderToNearby()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, thunderChainRadius, enemyLayerMask);
        List<Transform> chainedTargets = new List<Transform>();

        foreach (Collider col in hits)
        {
            if (col.gameObject == gameObject) continue;

            bool wasChained = false;

            // Optional chain damage
            if (thunderChainDamage > 0f && col.TryGetComponent<HealthComponent>(out var neighborHealth))
            {
                neighborHealth.TakeDamage(new DamageData(thunderChainDamage, GameplayTags.Element.none, gameObject));
                wasChained = true;
            }

            // Apply stun to nearby enemies that aren't protected by an active shield
            if (col.TryGetComponent<TagSystem>(out var neighborTags))
            {
                bool isShielded = col.TryGetComponent<ElementalShieldComponent>(out var shield) && shield.HasShield;
                if (!isShielded)
                {
                    neighborTags.add(GameplayTags.StatusEffect.stunned);
                    wasChained = true;
                }
            }

            if (wasChained && !chainedTargets.Contains(col.transform))
            {
                chainedTargets.Add(col.transform);
            }
        }

        if (chainedTargets.Count > 0)
        {
            onThunderChained?.Invoke(chainedTargets);
        }
    }

    private void StartEffectRoutine(string tag, IEnumerator routine)
    {
        if (activeRoutines.TryGetValue(tag, out Coroutine oldRoutine) && oldRoutine != null)
        {
            StopCoroutine(oldRoutine);
        }
        activeRoutines[tag] = StartCoroutine(routine);
    }

    private IEnumerator BurningRoutine()
    {
        float elapsed = 0f;
        while (elapsed < burnDuration)
        {
            yield return new WaitForSeconds(burnTickInterval);
            elapsed += burnTickInterval;
            onStatusTick?.Invoke(GameplayTags.StatusEffect.burning);
            health.TakeDamage(new DamageData(burnTickDamage, GameplayTags.Element.none, gameObject));
        }

        activeRoutines.Remove(GameplayTags.StatusEffect.burning);
        tags.removeStack(GameplayTags.StatusEffect.burning);
    }

    private IEnumerator TimedTagRoutine(string tag, float duration)
    {
        yield return new WaitForSeconds(duration);

        activeRoutines.Remove(tag);
        tags.removeStack(tag);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, thunderChainRadius);
    }
}
