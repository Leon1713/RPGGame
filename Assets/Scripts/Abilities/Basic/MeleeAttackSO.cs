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

    public override void onActivate(AbilityPayload payload)
    {
        if (payload.Animator != null && !string.IsNullOrEmpty(animationTrigger))
        {
            payload.Animator.SetTrigger(animationTrigger);
        }

        Transform attackerTransform = payload.Transform;
        Vector3 sphereCenter = attackerTransform.position + attackerTransform.TransformDirection(hitboxOffset);

        Collider[] hits = Physics.OverlapSphere(sphereCenter, attackRange, enemyLayers);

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

            if (col.TryGetComponent<TagSystem>(out var targetTags))
            {
                targetTags.add(GameplayTags.State.hit);
                if(!targetTags.has(GameplayTags.State.hitStun))
                {
                    targetTags.add(GameplayTags.State.hitStun);

                    if (col.TryGetComponent<LocomotionController>(out var targetMotor))
                    {

                        Vector3 knockbackDir = (col.transform.position - attackerTransform.position).normalized;
                        targetMotor.setForce(knockbackDir * 4f + Vector3.up * 5f, ForceMode.Impulse);
                    }

                }
            }

            if (col.TryGetComponent<HealthComponent>(out var targetHealth))
            {
                DamageData damage = new DamageData(baseDamage, elementTag, payload.Entity);
                targetHealth.TakeDamage(damage);
            }
        }
    }
}
