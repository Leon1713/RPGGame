using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Self-contained gameplay component managing melee attack activation, cooldowns, durations,
/// input buffering, animation event relay, cone+sphere hit detection, and Gameplay Tag state.
/// </summary>
[RequireComponent(typeof(TagSystem))]
public class MeleeAttackComponent : MonoBehaviour
{
    [Header("Damage & Element")]
    public float baseDamage = 20f;
    [Tooltip("Fallback element tag used only when no ElementSystem or active element.* tag is present.")]
    public string fallbackElementTag = GameplayTags.Element.none;

    [Header("Hitbox Shape")]
    public float attackRange = 1.5f;
    public float attackAngle = 90f;
    public Vector3 hitboxOffset = new Vector3(0f, 1.0f, 0.5f);
    public LayerMask enemyLayers = (1 << 6) | (1 << 8); // Layer 6: Enemy, Layer 8: Interactables

    [Header("Knockback")]
    public float targetKnockbackSpeed = 5f;
    public float attackerRecoilSpeed = 10f;

    [Header("Timing & Input Buffering")]
    public float attackCooldown = 0.4f;
    public float attackDuration = 0.2f;
    public float inputBufferTime = 0.2f;

    [Header("Animation")]
    public string animationTrigger = "Attack";

    [Header("VFX")]
    [Tooltip("Optional slash particle effect played when the melee attack starts. Auto-resolved from child ParticleSystems if left empty.")]
    public ParticleSystem slashVFX;

    [Header("Gameplay Tag Requirements")]
    public TagRequirements tagRequirements = new TagRequirements
    {
        requiredTags = new List<string> { GameplayTags.Weapon.melee },
        blockingTags = new List<string>
        {
            GameplayTags.StatusEffect.stunned,
            GameplayTags.StatusEffect.frozen,
            GameplayTags.Weapon.ranged,
            GameplayTags.State.hitStun,
            GameplayTags.State.dead
        },
        interruptTags = new List<string>
        {
            GameplayTags.StatusEffect.stunned,
            GameplayTags.StatusEffect.frozen,
            GameplayTags.State.dead
        },
        tagsAddedWhileActive = new List<string>
        {
            GameplayTags.State.attacking
        }
    };

    [Header("Hitbox Visualization")]
    public bool drawDebugHitbox = false;
    public float debugDrawDuration = 0.5f;
    public Color hitboxColor = new Color(1f, 0.2f, 0.2f, 0.85f);
    public Color hitTargetColor = Color.green;

    public bool IsAttacking => isAttacking;
    public bool IsOnCooldown => cooldownTimer > 0f;

    private TagSystem tags;
    private ElementSystem elementSystem;
    private IKnockbackable selfKnockback;
    private Animator animator;
    private CombatAnimationRelay animRelay;

    private bool isAttacking;
    private bool hasAppliedActiveTags;
    private float cooldownTimer;
    private float durationTimer;
    private bool hasBufferedAttack;
    private float inputBufferTimer;

    private readonly HashSet<IDamageable> damagedInCurrentSwing = new HashSet<IDamageable>();

    private void Awake()
    {
        tags = GetComponent<TagSystem>();
        elementSystem = GetComponent<ElementSystem>();
        selfKnockback = GetComponent<IKnockbackable>();
        animator = GetComponentInChildren<Animator>();
        animRelay = GetComponentInChildren<CombatAnimationRelay>();

        if (slashVFX == null)
        {
            ParticleSystem[] childSystems = GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem ps in childSystems)
            {
                if (ps.name.IndexOf("Slash", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    slashVFX = ps;
                    break;
                }
            }
        }
    }

    private void OnEnable()
    {
        if (tags != null)
        {
            tags.onTagAdded += HandleTagAdded;
        }
    }

    private void OnDisable()
    {
        if (tags != null)
        {
            tags.onTagAdded -= HandleTagAdded;
        }
        CleanupActiveAttack();
        ClearInputBuffer();
    }

    private void OnDestroy()
    {
        CleanupActiveAttack();
    }

    /// <summary>
    /// Requests a melee attack. If the attack cannot activate immediately (e.g., on cooldown),
    /// buffers the request for <see cref="inputBufferTime"/> seconds.
    /// </summary>
    public void RequestAttack()
    {
        if (TryStartAttack())
        {
            ClearInputBuffer();
            return;
        }

        if (inputBufferTime > 0f)
        {
            hasBufferedAttack = true;
            inputBufferTimer = inputBufferTime;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= dt;
        }

        if (isAttacking)
        {
            if (tagRequirements.ShouldInterrupt(tags))
            {
                InterruptAttack();
            }
            else if (attackDuration > 0f)
            {
                durationTimer -= dt;
                if (durationTimer <= 0f)
                {
                    CompleteAttack();
                }
            }
            else
            {
                CompleteAttack();
            }
        }

        if (hasBufferedAttack)
        {
            inputBufferTimer -= dt;
            if (inputBufferTimer <= 0f)
            {
                ClearInputBuffer();
            }
            else if (TryStartAttack())
            {
                ClearInputBuffer();
            }
        }
    }

    public bool CanAttack()
    {
        if (isAttacking) return false;
        if (cooldownTimer > 0f) return false;
        return tagRequirements.CanActivate(tags);
    }

    public bool TryStartAttack()
    {
        if (!CanAttack()) return false;

        isAttacking = true;
        animator.SetBool("isAttack", isAttacking);
        durationTimer = attackDuration;
        cooldownTimer = attackCooldown;

        tagRequirements.ApplyActiveTags(tags);
        hasAppliedActiveTags = true;

        if (animator != null && !string.IsNullOrEmpty(animationTrigger))
        {
            animator.SetTrigger(animationTrigger);
        }

        if (animRelay != null)
        {
            animRelay.RegisterAttackCallback(
                onHit: PerformAttack,
                onComplete: CompleteAttack
            );
        }
        else
        {
            // Fallback when no CombatAnimationRelay is present on the character
            PerformAttack();
        }

        return true;
    }

    /// <summary>
    /// Resolves the active element from the authoritative ElementSystem, falling back to TagSystem.
    /// </summary>
    public string GetActiveElement()
    {
        if (elementSystem != null && !string.IsNullOrEmpty(elementSystem.currentSelectedElement))
        {
            return elementSystem.currentSelectedElement;
        }

        if (tags != null)
        {
            string activeElementTag = tags.getActiveTagWithPrefix("element.");
            if (!string.IsNullOrEmpty(activeElementTag))
            {
                return activeElementTag;
            }
        }

        return string.IsNullOrEmpty(fallbackElementTag) ? GameplayTags.Element.none : fallbackElementTag;
    }

    /// <summary>
    /// Executes sphere + cone hit detection and applies tags, knockback, and damage via interfaces.
    /// </summary>
    public void PerformAttack()
    {
        if (slashVFX != null)
        {
            slashVFX.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            slashVFX.Play(true);
        }

        Transform attackerTransform = transform;
        Vector3 sphereCenter = attackerTransform.position + attackerTransform.TransformDirection(hitboxOffset);

        Collider[] hits = Physics.OverlapSphere(sphereCenter, attackRange, enemyLayers, QueryTriggerInteraction.Collide);
        List<Vector3> hitPositions = new List<Vector3>();
        damagedInCurrentSwing.Clear();

        string activeElement = GetActiveElement();
        DamageData damage = new DamageData(baseDamage, activeElement, gameObject);

        foreach (Collider col in hits)
        {
            if (col == null || col.gameObject == gameObject || col.transform.IsChildOf(attackerTransform))
            {
                continue;
            }

            if (col.gameObject.GetComponentInParent<DragonBoss>() && PlayerElementManager.Instance)
            {
                col.gameObject.GetComponentInParent<DragonBoss>().ApplyDamage(PlayerElementManager.Instance.lastElement, true);
            }

            Vector3 dirToTarget = col.transform.position - attackerTransform.position;
            dirToTarget.y = 0f;

            Vector3 forward = attackerTransform.forward;
            forward.y = 0f;
            if (dirToTarget.sqrMagnitude > 0.001f && forward.sqrMagnitude > 0.001f)
            {
                float angle = Vector3.Angle(forward.normalized, dirToTarget.normalized);
                if (angle > attackAngle * 0.5f)
                {
                    continue;
                }
            }

            hitPositions.Add(col.bounds.center);

            if (col.TryGetComponent<TagSystem>(out var targetTags))
            {
                targetTags.add(GameplayTags.State.hit);
                if (!targetTags.has(GameplayTags.State.hitStun))
                {
                    targetTags.add(GameplayTags.State.hitStun);
                    tags?.add(GameplayTags.State.hitStun);

                    if (col.TryGetComponent<IKnockbackable>(out var targetKnockback))
                    {
                        Vector3 knockbackDir = (col.transform.position - attackerTransform.position).normalized;
                        Vector3 currentVel = selfKnockback != null ? selfKnockback.Velocity : Vector3.zero;
                        Vector3 enemyCurrentVel = targetKnockback.Velocity;
                        Vector3 targetResult = (knockbackDir * targetKnockbackSpeed) - enemyCurrentVel;
                        knockbackDir.y = 0f;
                        targetKnockback.ApplyKnockback(targetResult);

                        Vector3 attackerResult = -(knockbackDir * attackerRecoilSpeed) - currentVel;
                        selfKnockback?.ApplyKnockback(attackerResult);
                    }
                }
            }

            // Deliver DamageData via IDamageable (covers HealthComponent, Puzzle subclasses, etc.)
            if (col.TryGetComponent<IDamageable>(out var directDamageable) && damagedInCurrentSwing.Add(directDamageable))
            {
                directDamageable.TakeDamage(damage);
            }

            IDamageable parentDamageable = col.GetComponentInParent<IDamageable>();
            if (parentDamageable != null && damagedInCurrentSwing.Add(parentDamageable))
            {
                parentDamageable.TakeDamage(damage);
            }
        }

        if (drawDebugHitbox)
        {
            DrawDebugVisual(attackerTransform.position, sphereCenter, attackerTransform.forward, hitPositions);
        }
    }

    public void CompleteAttack()
    {
        CleanupActiveAttack();
        animator.SetBool("isAttack", isAttacking);
    }

    public void InterruptAttack()
    {
        CleanupActiveAttack();
    }

    private void HandleTagAdded(string addedTag)
    {
        if (isAttacking && tagRequirements.IsInterruptTag(addedTag))
        {
            InterruptAttack();
        }
    }

    private void CleanupActiveAttack()
    {
        animRelay?.ClearCallbacks();

        if (hasAppliedActiveTags)
        {
            tagRequirements.RemoveActiveTags(tags);
            hasAppliedActiveTags = false;
        }
        isAttacking = false;
        durationTimer = 0f;
    }

    private void ClearInputBuffer()
    {
        hasBufferedAttack = false;
        inputBufferTimer = 0f;
    }

    private void DrawDebugVisual(Vector3 attackerPos, Vector3 center, Vector3 forward, List<Vector3> hitPositions)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        int segments = 24;
        float angleStep = 360f / segments;
        for (int i = 0; i < segments; i++)
        {
            float a1 = Mathf.Deg2Rad * (i * angleStep);
            float a2 = Mathf.Deg2Rad * ((i + 1) * angleStep);

            Vector3 xz1 = center + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * attackRange;
            Vector3 xz2 = center + new Vector3(Mathf.Cos(a2), 0, Mathf.Sin(a2)) * attackRange;
            Debug.DrawLine(xz1, xz2, hitboxColor, debugDrawDuration);

            Vector3 xy1 = center + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * attackRange;
            Vector3 xy2 = center + new Vector3(Mathf.Cos(a2), Mathf.Sin(a2), 0) * attackRange;
            Debug.DrawLine(xy1, xy2, new Color(hitboxColor.r, hitboxColor.g, hitboxColor.b, 0.35f), debugDrawDuration);

            Vector3 yz1 = center + new Vector3(0, Mathf.Sin(a1), Mathf.Cos(a1)) * attackRange;
            Vector3 yz2 = center + new Vector3(0, Mathf.Sin(a2), Mathf.Cos(a2)) * attackRange;
            Debug.DrawLine(yz1, yz2, new Color(hitboxColor.r, hitboxColor.g, hitboxColor.b, 0.35f), debugDrawDuration);
        }

        float halfAngle = attackAngle * 0.5f;
        Vector3 leftDir = Quaternion.Euler(0, -halfAngle, 0) * forward;
        Vector3 rightDir = Quaternion.Euler(0, halfAngle, 0) * forward;
        Vector3 origin = attackerPos + Vector3.up * hitboxOffset.y;

        float coneReach = attackRange + hitboxOffset.magnitude;
        Debug.DrawRay(origin, leftDir * coneReach, Color.yellow, debugDrawDuration);
        Debug.DrawRay(origin, rightDir * coneReach, Color.yellow, debugDrawDuration);
        Debug.DrawRay(origin, forward * coneReach, Color.yellow, debugDrawDuration);

        int arcSegments = 16;
        float arcStep = attackAngle / arcSegments;
        for (int i = 0; i < arcSegments; i++)
        {
            float ang1 = -halfAngle + i * arcStep;
            float ang2 = -halfAngle + (i + 1) * arcStep;
            Vector3 p1 = origin + (Quaternion.Euler(0, ang1, 0) * forward) * coneReach;
            Vector3 p2 = origin + (Quaternion.Euler(0, ang2, 0) * forward) * coneReach;
            Debug.DrawLine(p1, p2, Color.yellow, debugDrawDuration);
        }

        foreach (Vector3 targetCenter in hitPositions)
        {
            Debug.DrawLine(center, targetCenter, hitTargetColor, debugDrawDuration);
            Debug.DrawRay(targetCenter + Vector3.left * 0.25f, Vector3.right * 0.5f, hitTargetColor, debugDrawDuration);
            Debug.DrawRay(targetCenter + Vector3.down * 0.25f, Vector3.up * 0.5f, hitTargetColor, debugDrawDuration);
            Debug.DrawRay(targetCenter + Vector3.back * 0.25f, Vector3.forward * 0.5f, hitTargetColor, debugDrawDuration);
        }
    }

    public void DrawGizmoPreview(Transform root)
    {
        if (root == null) return;

        Vector3 center = root.position + root.TransformDirection(hitboxOffset);
        Gizmos.color = hitboxColor;
        Gizmos.DrawWireSphere(center, attackRange);

        Vector3 forward = root.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        float halfAngle = attackAngle * 0.5f;
        Vector3 leftDir = Quaternion.Euler(0, -halfAngle, 0) * forward;
        Vector3 rightDir = Quaternion.Euler(0, halfAngle, 0) * forward;
        Vector3 origin = root.position + Vector3.up * hitboxOffset.y;

        float reach = attackRange + hitboxOffset.magnitude;
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(origin, leftDir * reach);
        Gizmos.DrawRay(origin, rightDir * reach);
        Gizmos.DrawRay(origin, forward * reach);
    }

    private void OnDrawGizmosSelected()
    {
        DrawGizmoPreview(transform);
    }
}
