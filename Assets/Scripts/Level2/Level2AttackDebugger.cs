using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// TEMPORARY test helper. Put it on the Player, press Play and attack.
/// Prints to the Console whether the attack started, and if not, exactly why
/// (missing / blocking tags, cooldown, input not firing) plus what is inside the hit area.
/// Remove it once attacks work.
/// </summary>
public class Level2AttackDebugger : MonoBehaviour
{
    MeleeAttackComponent mac;
    TagSystem tags;

    void Awake()
    {
        mac = GetComponent<MeleeAttackComponent>();
        tags = GetComponent<TagSystem>();
        Debug.Log("[AttackDebug] Ready on '" + name + "'. MeleeAttackComponent: " + (mac != null ? "found" : "MISSING")
                  + ", TagSystem: " + (tags != null ? "found" : "MISSING"));
    }

    // LateUpdate runs after InputBroker.Update, so we can see whether it already started the attack this frame
    void LateUpdate()
    {
        bool actionPressed = false;
        InputAction attack = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Attack") : null;
        if (attack == null)
        {
            if (Input.GetMouseButtonDown(0))
                Debug.LogWarning("[AttackDebug] Clicked, but the input action 'Player/Attack' was not found (project-wide Input Actions not set).");
            return;
        }
        actionPressed = attack.WasPressedThisFrame();

        if (!actionPressed)
        {
            if (Input.GetMouseButtonDown(0))
                Debug.LogWarning("[AttackDebug] Mouse clicked, but 'Player/Attack' did NOT fire. Is the Attack action enabled / bound to Left Button?");
            return;
        }

        if (mac == null) { Debug.LogWarning("[AttackDebug] Attack pressed, but there is no MeleeAttackComponent on " + name); return; }

        StringBuilder sb = new StringBuilder("[AttackDebug] Attack pressed. Element = ").Append(mac.GetActiveElement()).Append(". ");

        if (mac.IsAttacking || mac.IsOnCooldown)
        {
            sb.Append("Attack STARTED OK. ");
        }
        else
        {
            sb.Append("Attack did NOT start. ");
            TagRequirements req = mac.tagRequirements;
            if (req.requiredTags != null)
                foreach (string t in req.requiredTags)
                    if (!tags.has(t)) sb.Append("Missing required tag '").Append(t).Append("'. ");
            if (req.blockingTags != null)
                foreach (string t in req.blockingTags)
                    if (tags.has(t)) sb.Append("Blocked by tag '").Append(t).Append("'. ");
        }

        // What is inside the swing area right now?
        Vector3 center = transform.position + transform.TransformDirection(mac.hitboxOffset);
        Collider[] hits = Physics.OverlapSphere(center, mac.attackRange, mac.enemyLayers, QueryTriggerInteraction.Collide);
        sb.Append("Hittable things in range: ");
        int count = 0;
        foreach (Collider c in hits)
        {
            if (c.transform.IsChildOf(transform)) continue;
            sb.Append(c.name).Append(" (layer ").Append(LayerMask.LayerToName(c.gameObject.layer)).Append("), ");
            count++;
        }
        if (count == 0) sb.Append("NONE - move closer / face the target, and check its layer is Interactables or Enemy.");

        Debug.Log(sb.ToString());
    }
}
