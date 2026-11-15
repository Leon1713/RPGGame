using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class AnimationController : MonoBehaviour
{
    TagSystem tags;
    Animator animator;
    public Rig aimRig;

    HealthComponent health;
    public LocomotionController locomotionController;

    public StatusEffectListener statusListener;

    bool isDead = false;
    private void Awake()
    {
        tags = GetComponent<TagSystem>();
        animator = GetComponent<Animator>();
        locomotionController = GetComponent<LocomotionController>();
        health = GetComponent<HealthComponent>();
        health.onDeath += () =>
        {
            isDead = true;
            aimRig.weight = 0;
            animator.SetLayerWeight(animator.GetLayerIndex("Aim layer"), 0);
            animator.SetBool("isDead", true);
        };
        tags.onTagAdded += onHitStun;
        tags.onTagRemoved += onHitStunRemove;
    }

    private void onHitStun(string tags)
    {
        if(tags == GameplayTags.State.hit_anim)
        {
            animator.SetLayerWeight(animator.GetLayerIndex("Aim layer"), 0);
            aimRig.weight = 0;
            animator.SetBool("isHitStun", true);
            StartCoroutine(TimedTagRoutine(tags, .2f));
        }
    }

    private IEnumerator TimedTagRoutine(string tag, float duration)
    {
        yield return new WaitForSeconds(duration);

        tags.removeStack(tag);
    }

    private void onHitStunRemove(string tags)
    {
        if(tags == GameplayTags.State.hit_anim)
        {
            animator.SetLayerWeight(animator.GetLayerIndex("Aim layer"), 1);
            aimRig.weight = 1;
            animator.SetBool("isHitStun", false);
        }
        else if (tags == GameplayTags.State.dead)
        {
            isDead = false;
            animator.SetBool("isDead", false);
            animator.SetLayerWeight(animator.GetLayerIndex("Aim layer"), 1);
            aimRig.weight = 1;
        }
    }
    private void Start()
    {
        
    }
    private void Update()
    {
        if (isDead)
        {
            aimRig.weight = 0;
            animator.SetLayerWeight(animator.GetLayerIndex("Aim layer"), 0);
            return;
        }

        if (tags.has(GameplayTags.Weapon.range) || tags.has(GameplayTags.Weapon.ranged))
        {
            // turn on aim weights
            aimRig.weight = Mathf.Lerp(aimRig.weight, 1f, Time.deltaTime * 10);
            animator.SetBool("isRange", true);
            //int layerIndex = animator.GetLayerIndex("Aim layer");
            //animator.SetLayerWeight(layerIndex, Mathf.Lerp(animator.GetLayerWeight(layerIndex), 1f, Time.deltaTime * 10));

        }
        else
        {
            aimRig.weight = Mathf.Lerp(aimRig.weight, 0f, Time.deltaTime * 10);
            animator.SetBool("isRange", false);
            //int layerIndex = animator.GetLayerIndex("Aim layer");
            //animator.SetLayerWeight(layerIndex, Mathf.Lerp(animator.GetLayerWeight(layerIndex), 0f, Time.deltaTime * 10));
        }

        animator.SetBool("isMoving", locomotionController.isMoving);
        animator.SetBool("isGrounded", locomotionController.isGrounded);
       
    }

    private void OnDestroy()
    {
        tags.onTagAdded -= onHitStun;
        tags.onTagRemoved -= onHitStunRemove;
    }
}
