using UnityEngine;
using UnityEngine.Animations.Rigging;

public class AnimationController : MonoBehaviour
{
    TagSystem tags;
    Animator animator;
    public Rig aimRig;

    public LocomotionController locomotionController;
    private void Awake()
    {
        tags = GetComponent<TagSystem>();
        animator = GetComponent<Animator>();
        locomotionController = GetComponent<LocomotionController>();
    }

    private void Start()
    {
        
    }
    private void Update()
    {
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
}
