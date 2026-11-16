using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(TagSystem))]
public class RangeComponent : MonoBehaviour
{
    [Header("Timers Config")]
    public float coolDown;
    public float inputBufferTime;
    public float duration;
    [Header("Animation")]
    public bool isShooting;

    public Animator animator;

    public float projectileSpeed;

    public TagSystem tags;
    public float damage;
    public ElementSystem elementSystem;

    public string fallbackElementTag = GameplayTags.Element.none;
    public GameObject boltPrefab;
    [Header("Timers")]
    public float cooldownTimer;
    public float bufferTimer;
    public float durationTimer;
    [Header("Offset")]
    public float heightOffset;

    public bool isHitScan;

    public Transform exit;
    public Transform target;

    public bool canActivate()
    {
        if (cooldownTimer > 0) return false;
        if (durationTimer > 0) return false;
        if (tagRequirements.CanActivate(tags)) return true;
        return false;
    }

    public bool tryActivate()
    {
        if (!(canActivate())) return false;
        isShooting = true;
        durationTimer = duration;
        cooldownTimer = coolDown;
        tagRequirements.ApplyActiveTags(tags);

        if (TryGetComponent<InputBroker>(out _) || CompareTag("Player"))
        {
            GameAudioManager.PlayRangedAttack();
        }
        else
        {
            GameAudioManager.PlayEnemyAttack();
        }

        if(animator != null)
        {
            animator.SetBool("isShooting", true);
        }

        performAttack();
        return true;
    }

    public void performAttack()
    {
        Vector3 projectileDir = (target.position + Vector3.up * heightOffset) - exit.position;
        // send element + damage to arrow
        GameObject bolt = GameObject.Instantiate(boltPrefab);
        bolt.transform.position = exit.position;
        bolt.transform.rotation = Quaternion.LookRotation(projectileDir.normalized);
        bolt.GetComponent<RangeProjectiles>().data = new DamageData(damage, GetActiveElement());
        bolt.GetComponent<RangeProjectiles>().origin = (1 << this.gameObject.layer);
        //bolt.GetComponent<Rigidbody>().AddForce(projectileSpeed  * projectileDir.normalized, ForceMode.Impulse);
        bolt.GetComponent<Rigidbody>().linearVelocity = (projectileSpeed * projectileDir.normalized) / bolt.GetComponent<Rigidbody>().mass;
        
    }

    private void Update()
    {
        cooldownTimer -= Time.deltaTime;
        durationTimer -= Time.deltaTime;
        bufferTimer -= Time.deltaTime;
    }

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

    public TagRequirements tagRequirements = new TagRequirements
    {
        requiredTags = new List<string> {  GameplayTags.Weapon.range },
        blockingTags = new List<string>
        {
            GameplayTags.StatusEffect.stunned,
            GameplayTags.StatusEffect.frozen,
            GameplayTags.Weapon.melee,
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

   


}
