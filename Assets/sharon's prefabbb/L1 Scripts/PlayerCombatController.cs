using UnityEngine;

/// <summary>
/// Reads input and drives the player's melee combat.
/// Element switching is already handled by ElementSystem.Update() (Q + 1-4 keys),
/// so this script only handles melee attacks and tutorial hint triggers.
/// </summary>
[RequireComponent(typeof(InputHandler))]
[RequireComponent(typeof(MeleeAttackComponent))]
public class PlayerCombatController : MonoBehaviour
{
    [Header("References")]
    public InputHandler input;
    public MeleeAttackComponent melee;
    public ElementSystem elements;

    [Header("Tutorial Hint Triggers")]
    public bool logHintEvents = true;

    bool firstAttack, firstElement;

    void Awake()
    {
        if (input == null)    input    = GetComponent<InputHandler>();
        if (melee == null)    melee    = GetComponent<MeleeAttackComponent>();
        if (elements == null) elements = GetComponent<ElementSystem>();

        var tags = GetComponent<TagSystem>();
        if (tags != null && !tags.has(GameplayTags.Weapon.melee))
        {
            tags.add(GameplayTags.Weapon.melee);
            Debug.Log("[PlayerCombatController] Added weapon.melee tag");
        }
    }

    void Update()
    {
        HandleMelee();
        HandleElementHintTrigger();
    }

    void HandleMelee()
    {
        if (input.getMouseButtonThisFrame(0))
        {
            // Don't melee if fire element is equipped (let the beam handle it)
            if (elements != null && elements.currentSelectedElement == GameplayTags.Element.fire)
                return;

            Debug.Log($"[PlayerCombatController] LMB clicked. CanAttack={melee.CanAttack()}");

            if (logHintEvents && !firstAttack)
            {
                firstAttack = true;
                Zone1HUD.OnAttackUsed();
            }

            melee.RequestAttack();
        }
    }

    // Just triggers the tutorial hint fade — ElementSystem handles the actual switching
    void HandleElementHintTrigger()
    {
        if (logHintEvents && !firstElement)
        {
            if (Input.GetKeyDown(KeyCode.Q) ||
                Input.GetKeyDown(KeyCode.Alpha1) ||
                Input.GetKeyDown(KeyCode.Alpha2) ||
                Input.GetKeyDown(KeyCode.Alpha3) ||
                Input.GetKeyDown(KeyCode.Alpha4))
            {
                firstElement = true;
                Zone1HUD.OnElementCycled();
            }
        }
    }
}