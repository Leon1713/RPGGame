using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controls the high-resolution Player HUD:
/// - Smooth lerping health bar with damage-ghost lag effect.
/// - Active element badge (None, Fire, Frost, Thunder).
/// - Current weapon mode badge (Melee vs Ranged).
/// </summary>
public class PlayerHUDController : MonoBehaviour
{
    public enum ElementType { None, Fire, Frost, Thunder }
    public enum WeaponMode { Melee, Range }

    [Header("Health Bar References")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Slider ghostDamageSlider; // Lagging bar behind main health
    [SerializeField] private TextMeshProUGUI healthText; // Optional: "100 / 100"
    [SerializeField] private Image healthHeartIcon; // High-res heart icon

    [Header("Element Feedback")]
    [SerializeField] private Image elementIconImage;
    [SerializeField] private Sprite iconElementNone;
    [SerializeField] private Sprite iconElementFire;
    [SerializeField] private Sprite iconElementFrost;
    [SerializeField] private Sprite iconElementThunder;

    [Header("Weapon Mode Feedback")]
    [SerializeField] private Image weaponIconImage;
    [SerializeField] private Sprite iconWeaponMelee;
    [SerializeField] private Sprite iconWeaponRange;

    [Header("Settings & Polish")]
    [SerializeField] private float ghostLagSpeed = 2.5f;
    [SerializeField] private float ghostDelay = 0.4f;
    [SerializeField] private Color healthNormalColor = new Color(0.93f, 0.18f, 0.25f, 1f);
    [SerializeField] private Color healthLowColor = new Color(0.95f, 0.1f, 0.1f, 1f);

    private Coroutine ghostCoroutine;
    private float currentMaxHealth = 100f;
    private float targetHealth = 100f;

    public static PlayerHUDController Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Initialize HUD with max health
    /// </summary>
    public void InitHUD(float maxHealth)
    {
        currentMaxHealth = maxHealth;
        targetHealth = maxHealth;

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = maxHealth;
        }

        if (ghostDamageSlider != null)
        {
            ghostDamageSlider.maxValue = maxHealth;
            ghostDamageSlider.value = maxHealth;
        }

        UpdateHealthLabel(maxHealth, maxHealth);
    }

    /// <summary>
    /// Call whenever player health changes
    /// </summary>
    public void SetHealth(float newHealth)
    {
        targetHealth = Mathf.Clamp(newHealth, 0f, currentMaxHealth);

        if (healthSlider != null)
        {
            healthSlider.value = targetHealth;
        }

        UpdateHealthLabel(targetHealth, currentMaxHealth);

        // Start delayed lag bar animation
        if (ghostDamageSlider != null)
        {
            if (ghostCoroutine != null) StopCoroutine(ghostCoroutine);
            ghostCoroutine = StartCoroutine(AnimateGhostBar(targetHealth));
        }
    }

    private IEnumerator AnimateGhostBar(float targetVal)
    {
        yield return new WaitForSeconds(ghostDelay);

        while (Mathf.Abs(ghostDamageSlider.value - targetVal) > 0.1f)
        {
            ghostDamageSlider.value = Mathf.Lerp(ghostDamageSlider.value, targetVal, Time.deltaTime * ghostLagSpeed);
            yield return null;
        }

        ghostDamageSlider.value = targetVal;
    }

    private void UpdateHealthLabel(float current, float max)
    {
        if (healthText != null)
        {
            healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }
    }

    /// <summary>
    /// Update the element feedback sprite
    /// </summary>
    public void SetElement(ElementType element)
    {
        if (elementIconImage == null) return;

        switch (element)
        {
            case ElementType.Fire:
                elementIconImage.sprite = iconElementFire;
                break;
            case ElementType.Frost:
                elementIconImage.sprite = iconElementFrost;
                break;
            case ElementType.Thunder:
                elementIconImage.sprite = iconElementThunder;
                break;
            default:
                elementIconImage.sprite = iconElementNone;
                break;
        }
    }

    /// <summary>
    /// Update current weapon mode visual feedback
    /// </summary>
    public void SetWeaponMode(WeaponMode mode)
    {
        if (weaponIconImage == null) return;

        weaponIconImage.sprite = (mode == WeaponMode.Melee) ? iconWeaponMelee : iconWeaponRange;
    }
}
