using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MeleeAttack", menuName = "Scriptable Objects/Ability/Melee Attack")]
public class MeleeAttackSO : AbilitySO
{
    [Header("Damage & Element")]
    public float baseDamage = 20f;
    public string elementTag = GameplayTags.Element.none;

    [Header("Hitbox Shape")]
    public float attackRange = 2.0f;
    public float attackAngle = 90f;
    public Vector3 hitboxOffset = new Vector3(0f, 1.0f, 0.5f);
    public LayerMask enemyLayers = 1 << 6; // Layer 6: Enemy

    [Header("Animation")]
    public string animationTrigger = "Attack";

    [Header("Hitbox Visualization")]
    public bool drawDebugHitbox = true;
    public float debugDrawDuration = 0.5f;
    public Color hitboxColor = new Color(1f, 0.2f, 0.2f, 0.85f);
    public Color hitTargetColor = Color.green;

    /// <summary>
    /// Phase 1: The ability triggers the animation.
    /// </summary>
    public override void onActivate(AbilityPayload payload)
    {
        // 1. Ability triggers the animation
        if (payload.Animator != null && !string.IsNullOrEmpty(animationTrigger))
        {
            payload.Animator.SetTrigger(animationTrigger);
        }

        // 2. Wait for the animation to trigger the attack via CombatAnimationRelay
        CombatAnimationRelay relay = payload.AnimRelay;
        if (relay != null)
        {
            relay.RegisterAttackCallback(
                onHit: () => PerformAttack(payload),
                onComplete: () =>
                {
                    // Optional: Deactivate ability when the animation finishes
                    if (payload.TryGetComponent<AbilitySystem>(out var system))
                    {
                        system.tryDeactivate(abilityName);
                    }
                }
            );
        }
        else
        {
            // Fallback for prototyping without animation events: execute immediately
            PerformAttack(payload);
        }
    }

    /// <summary>
    /// Clean up pending callbacks if ability is cancelled early (e.g. stunned/frozen).
    /// </summary>
    public override void onDeactivate(AbilityPayload payload)
    {
        payload.AnimRelay?.ClearCallbacks();
    }

    /// <summary>
    /// Phase 2: The animation triggers the attack (hit detection & damage).
    /// Called when the animation reaches its strike/impact frame.
    /// </summary>
    public void PerformAttack(AbilityPayload payload)
    {
        Transform attackerTransform = payload.Transform;
        Vector3 sphereCenter = attackerTransform.position + attackerTransform.TransformDirection(hitboxOffset);

        Collider[] hits = Physics.OverlapSphere(sphereCenter, attackRange, enemyLayers, QueryTriggerInteraction.Collide);
        List<Vector3> hitPositions = new List<Vector3>();

        foreach (Collider col in hits)
        {
            if (col.gameObject == payload.Entity) continue;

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
                    payload.Tags.add(GameplayTags.State.hitStun);

                    if (col.TryGetComponent<LocomotionController>(out var targetMotor))
                    {
                        Vector3 knockbackDir = (col.transform.position - attackerTransform.position).normalized;
                        Vector3 currentVel = payload.Motor.rigidBody.linearVelocity;
                        Vector3 enemyCurrentVel = targetMotor.rigidBody.linearVelocity;
                        Vector3 result = (knockbackDir * 5) - enemyCurrentVel;
                        knockbackDir.y = 0f;
                        targetMotor.setForce(result, ForceMode.VelocityChange);
                        knockbackDir.y = 0f;
                        result = -(knockbackDir * 10) - currentVel;
                        payload.Motor.setForce(result, ForceMode.VelocityChange);
                    }
                }
            }

            if (col.TryGetComponent<HealthComponent>(out var targetHealth))
            {
                DamageData damage = new DamageData(baseDamage, elementTag, payload.Entity);
                targetHealth.TakeDamage(damage);
            }
            if(col.GetComponentInParent<Puzzle>() != null)
            {
                Puzzle puzzle = col.GetComponentInParent<Puzzle>();
                DamageData damage = new DamageData(baseDamage, elementTag, payload.Entity);
                puzzle.OnDamaged(damage);
            }
        }

        // Draw live debug visualization in Scene/Game view
        if (drawDebugHitbox)
        {
            DrawDebugVisual(attackerTransform.position, sphereCenter, attackerTransform.forward, hitPositions);
        }
    }

    /// <summary>
    /// Draws the live hitbox in Scene and Game view when an attack strikes.
    /// </summary>
    private void DrawDebugVisual(Vector3 attackerPos, Vector3 center, Vector3 forward, List<Vector3> hitPositions)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        // 1. Draw 3-axis wire sphere for OverlapSphere
        int segments = 24;
        float angleStep = 360f / segments;
        for (int i = 0; i < segments; i++)
        {
            float a1 = Mathf.Deg2Rad * (i * angleStep);
            float a2 = Mathf.Deg2Rad * ((i + 1) * angleStep);

            // Horizontal (XZ)
            Vector3 xz1 = center + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * attackRange;
            Vector3 xz2 = center + new Vector3(Mathf.Cos(a2), 0, Mathf.Sin(a2)) * attackRange;
            Debug.DrawLine(xz1, xz2, hitboxColor, debugDrawDuration);

            // Vertical (XY)
            Vector3 xy1 = center + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * attackRange;
            Vector3 xy2 = center + new Vector3(Mathf.Cos(a2), Mathf.Sin(a2), 0) * attackRange;
            Debug.DrawLine(xy1, xy2, new Color(hitboxColor.r, hitboxColor.g, hitboxColor.b, 0.35f), debugDrawDuration);

            // Vertical (YZ)
            Vector3 yz1 = center + new Vector3(0, Mathf.Sin(a1), Mathf.Cos(a1)) * attackRange;
            Vector3 yz2 = center + new Vector3(0, Mathf.Sin(a2), Mathf.Cos(a2)) * attackRange;
            Debug.DrawLine(yz1, yz2, new Color(hitboxColor.r, hitboxColor.g, hitboxColor.b, 0.35f), debugDrawDuration);
        }

        // 2. Draw angle cone edges and arc from character forward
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

        // 3. Highlight connected targets
        foreach (Vector3 targetCenter in hitPositions)
        {
            Debug.DrawLine(center, targetCenter, hitTargetColor, debugDrawDuration);
            Debug.DrawRay(targetCenter + Vector3.left * 0.25f, Vector3.right * 0.5f, hitTargetColor, debugDrawDuration);
            Debug.DrawRay(targetCenter + Vector3.down * 0.25f, Vector3.up * 0.5f, hitTargetColor, debugDrawDuration);
            Debug.DrawRay(targetCenter + Vector3.back * 0.25f, Vector3.forward * 0.5f, hitTargetColor, debugDrawDuration);
        }
    }

    /// <summary>
    /// Previews the hitbox in the Unity Scene View when the character is selected.
    /// </summary>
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
}
