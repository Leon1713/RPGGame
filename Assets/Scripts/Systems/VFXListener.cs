using UnityEngine;

[RequireComponent(typeof(TagSystem))]
public class VFXListener : MonoBehaviour
{
    [Header("One-Shot VFX (Play on Trigger)")]
    [SerializeField] private ParticleSystem hitImpactVFX;
    [SerializeField] private ParticleSystem burnTickVFX;
    [SerializeField] private ParticleSystem shieldBreakVFX;

    [Header("Looping Status VFX (Active While Tag Exists)")]
    [SerializeField] private GameObject frozenIceVFX;
    [SerializeField] private GameObject stunnedStarsVFX;

    [Header("Shield Visuals")]
    [SerializeField] private GameObject fireShieldBubble;
    [SerializeField] private GameObject frostShieldBubble;
    [SerializeField] private GameObject thunderShieldBubble;

    private TagSystem tags;
    private StatusEffectListener statusListener;
    private BurningVFX burningVFX; // optional procedural burning effect

    private LocomotionController motor;

    private void Awake()
    {
        motor = GetComponent<LocomotionController>();
        tags = GetComponent<TagSystem>();
        statusListener = GetComponent<StatusEffectListener>();
        burningVFX = GetComponent<BurningVFX>();
    }

    private void OnEnable()
    {
        tags.onTagAdded += OnTagAdded;
        tags.onTagIncrement += OnTagIncrement;
        tags.onTagRemoved += OnTagRemoved;

        if (statusListener != null)
        {
            statusListener.onStatusTick += OnStatusTick;
        }
    }

    private void OnDisable()
    {
        tags.onTagAdded -= OnTagAdded;
        tags.onTagIncrement -= OnTagIncrement;
        tags.onTagRemoved -= OnTagRemoved;

        if (statusListener != null)
        {
            statusListener.onStatusTick -= OnStatusTick;
        }
    }

    private void OnTagAdded(string tag)
    {
        switch (tag)
        {
            case GameplayTags.State.hit:
                if (hitImpactVFX != null) hitImpactVFX.Play();
                tags.removeStack(GameplayTags.State.hit);
                break;

            case GameplayTags.StatusEffect.burning:
                if (burnTickVFX != null) burnTickVFX.Play();
                if (burningVFX != null) burningVFX.StartBurning();
                break;

            case GameplayTags.StatusEffect.frozen:
                if (frozenIceVFX != null) frozenIceVFX.SetActive(true);
                break;

            case GameplayTags.StatusEffect.stunned:
                if (stunnedStarsVFX != null) stunnedStarsVFX.SetActive(true);
                break;

            case GameplayTags.State.shieldBroken:
                if (shieldBreakVFX != null) shieldBreakVFX.Play();
                break;

            case GameplayTags.Shield.fire:
                if (fireShieldBubble != null) fireShieldBubble.SetActive(true);
                break;

            case GameplayTags.Shield.frost:
                if (frostShieldBubble != null) frostShieldBubble.SetActive(true);
                break;

            case GameplayTags.Shield.thunder:
                if (thunderShieldBubble != null) thunderShieldBubble.SetActive(true);
                break;
        }
    }

    private void OnTagIncrement(string tag)
    {
        if (tag == GameplayTags.State.hit && hitImpactVFX != null)
        {
            hitImpactVFX.Play();
        }
    }

    private void OnStatusTick(string statusTag)
    {
        if (statusTag == GameplayTags.StatusEffect.burning)
        {
            if (burnTickVFX != null) burnTickVFX.Play();
            if (burningVFX != null) burningVFX.PlayTickFlare();
        }
    }

    private void OnTagRemoved(string tag)
    {
        switch (tag)
        {
            case GameplayTags.StatusEffect.burning:
                if (burningVFX != null) burningVFX.StopBurning();
                break;

            case GameplayTags.StatusEffect.frozen:
                if (frozenIceVFX != null) frozenIceVFX.SetActive(false);
                break;

            case GameplayTags.StatusEffect.stunned:
                if (stunnedStarsVFX != null) stunnedStarsVFX.SetActive(false);
                break;

            case GameplayTags.Shield.fire:
                if (fireShieldBubble != null) fireShieldBubble.SetActive(false);
                break;

            case GameplayTags.Shield.frost:
                if (frostShieldBubble != null) frostShieldBubble.SetActive(false);
                break;

            case GameplayTags.Shield.thunder:
                if (thunderShieldBubble != null) thunderShieldBubble.SetActive(false);
                break;
        }
    }
}
