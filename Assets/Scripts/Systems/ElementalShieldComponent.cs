using System;
using UnityEngine;
[RequireComponent(typeof(TagSystem))]
public class ElementalShieldComponent : MonoBehaviour
{
    [Header("Shield Configuration")]
    [SerializeField] private string shieldElement = GameplayTags.Element.fire;
    [SerializeField] private float maxShield = 100f;
    [SerializeField] private float currentShield;
    [Header("Elemental Affinities")]
    [Tooltip("Damage multiplier when attacked by the counter element (e.g. Frost vs Fire)")]
    [SerializeField] private float weaknessMultiplier = 2.5f;
    [Tooltip("Damage multiplier when attacked by the same element (e.g. Fire vs Fire)")]
    [SerializeField] private float resistanceMultiplier = 0.0f; // Immune or heavily resistant
    [Tooltip("Damage multiplier for physical or neutral elements")]
    [SerializeField] private float neutralMultiplier = 0.5f;
    private TagSystem tags;
    private string activeShieldTag;
    public bool HasShield => currentShield > 0f;
    public float CurrentShield => currentShield;
    public float MaxShield => maxShield;
    public event Action<float, float> onShieldChanged; // (current, max)
    public event Action onShieldBroken;
    private void Awake()
    {
        tags = GetComponent<TagSystem>();
    }
    private void Start()
    {
        InitShield(shieldElement, maxShield);
    }
    public void InitShield(string element, float maxAmount)
    {
        shieldElement = element;
        maxShield = maxAmount;
        currentShield = maxAmount;
        // Apply corresponding tag (e.g. "shield.fire")
        activeShieldTag = GetShieldTagForElement(shieldElement);
        if (!string.IsNullOrEmpty(activeShieldTag))
        {
            tags.add(activeShieldTag);
        }
        onShieldChanged?.Invoke(currentShield, maxShield);
    }
    /// <summary>
    /// Processes damage against the shield.
    /// Returns any overflow damage that bypasses to the mob's health.
    /// </summary>
    public float AbsorbDamage(DamageData damage)
    {
        if (!HasShield) return damage.amount;

        float multiplier = GetMultiplier(damage.element, shieldElement);
        float effectiveDamage = damage.amount * multiplier;
        float oldShield = currentShield;
        currentShield -= effectiveDamage;
        onShieldChanged?.Invoke(oldShield, Mathf.Max(0, currentShield));
        
        if (currentShield <= 0f)
        {
            float overflowRatio = effectiveDamage > 0 ? ((effectiveDamage - oldShield) / effectiveDamage) : 0f;
            float overflowHealthDamage = damage.amount * overflowRatio;
            BreakShield();
            return overflowHealthDamage;
        }
        return 0f; // All damage absorbed by shield
    }

    private void BreakShield()
    {
        currentShield = 0f;
        // Clean up shield tag
        if (!string.IsNullOrEmpty(activeShieldTag))
        {
            tags.removeStack(activeShieldTag);
        }
        // Apply stun/broken tags
        tags.add(GameplayTags.State.shieldBroken);
        tags.add(GameplayTags.StatusEffect.stunned);
        onShieldBroken?.Invoke();
    }
    /// <summary>
    /// Classic RPG rock-paper-scissors counter logic
    /// </summary>
    private float GetMultiplier(string attackElement, string shieldElem)
    {
        if (attackElement == shieldElem)
            return resistanceMultiplier; // Same element = Immune / Resists
        // Weakness Chart:
        // Frost douses Fire
        // Fire melts Frost
        // Frost/Fire grounds Thunder
        switch (shieldElem)
        {
            case GameplayTags.Element.fire:
                if (attackElement == GameplayTags.Element.frost) return weaknessMultiplier;
                break;
            case GameplayTags.Element.frost:
                if (attackElement == GameplayTags.Element.fire) return weaknessMultiplier;
                break;
            case GameplayTags.Element.thunder:
                if (attackElement == GameplayTags.Element.frost || attackElement == GameplayTags.Element.fire)
                    return weaknessMultiplier;
                break;
        }
        return neutralMultiplier; // Non-counter or physical attacks
    }
    private string GetShieldTagForElement(string element)
    {
        switch (element)
        {
            case GameplayTags.Element.fire: return GameplayTags.Shield.fire;
            case GameplayTags.Element.frost: return GameplayTags.Shield.frost;
            case GameplayTags.Element.thunder: return GameplayTags.Shield.thunder;
            default: return null;
        }
    }
}