using UnityEngine;
using System;
[RequireComponent(typeof(TagSystem))]
public class HealthComponent : MonoBehaviour, IDamageable
{
    public bool mustSpecifyElementToDamage = false; // If true, damage must have a valid element to be applied
    public string specifiedElementToDamage = GameplayTags.Element.none; // If mustSpecifyElementToDamage is true, this is the only element that can damage this entity
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;
    private ElementalShieldComponent shield;
    private TagSystem tags;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public event Action<float, float> onHealthChanged; // (oldVal, newVal)
    public event Action onDeath;

    private void Awake()
    {
        shield = GetComponent<ElementalShieldComponent>();
        tags = GetComponent<TagSystem>();
        currentHealth = maxHealth;
    }
    
    public void TakeDamage(DamageData damage)
    {
        if (currentHealth <= 0) return;
        float damageToHP = damage.amount;
        // 1. Absorb via shield if present
        if (shield != null && shield.HasShield && shield.isActiveAndEnabled)
        {
            damageToHP = shield.AbsorbDamage(damage);
        }
        // 2. Apply damage to health
        if (damageToHP > 0f)
        {
            
            // Check if the damage element is allowed
            if (mustSpecifyElementToDamage && damage.element != specifiedElementToDamage)
            {
                return;
            }

            float oldHealth = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - damageToHP);
            onHealthChanged?.Invoke(oldHealth, currentHealth);
            // Apply incoming element tag so StatusEffectListener can react
            if (!string.IsNullOrEmpty(damage.element) && damage.element != GameplayTags.Element.none)
            {
                switch(damage.element)
                {
                    case GameplayTags.Element.fire:
                        tags.add(GameplayTags.StatusEffect.burning);
                        break;
                    case GameplayTags.Element.frost:
                        tags.add(GameplayTags.StatusEffect.frozen);
                        break;
                    case GameplayTags.Element.thunder:
                        tags.add(GameplayTags.StatusEffect.stunned);
                        tags.add(GameplayTags.StatusEffect.thunder_chain_source);
                        break;
                }
            }
            if (currentHealth <= 0)
            {
                Die();
            }
        }
    }
    private void Die()
    {
        if (tags != null && !tags.has(GameplayTags.State.dead))
        {
            tags.add(GameplayTags.State.dead);
        }
        onDeath?.Invoke();
        Debug.Log($"{gameObject.name} died.");
    }

    public void ResetHealth()
    {
        float oldHealth = currentHealth;
        currentHealth = maxHealth;
        if (tags != null && tags.has(GameplayTags.State.dead))
        {
            tags.removeStack(GameplayTags.State.dead);
        }
        onHealthChanged?.Invoke(oldHealth, currentHealth);
    }
}
