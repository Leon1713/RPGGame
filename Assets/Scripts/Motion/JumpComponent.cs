using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Self-contained gameplay component managing ground and air jump activation,
/// jump physics calculation, cooldowns, input buffering, and Gameplay Tag restrictions.
/// Replaces JumpAbility (AbilitySO) and Ground Jump.asset.
/// </summary>
[RequireComponent(typeof(LocomotionController))]
[RequireComponent(typeof(TagSystem))]
public class JumpComponent : MonoBehaviour
{
    [Header("Jump Parameters")]
    [Tooltip("Number of allowed air jumps after leaving the ground (0 = ground jump only).")]
    public int numJumps = 0;
    public float jumpHeight = 2.0f;
    public float timeToApex = 0.4f;

    [Header("Timing & Input Buffering")]
    public float cooldown = 0f;
    public float inputBufferTime = 0.2f;

    [Header("Gameplay Tag Requirements")]
    public TagRequirements tagRequirements = new TagRequirements
    {
        requiredTags = new List<string> { GameplayTags.State.grounded },
        blockingTags = new List<string>
        {
            GameplayTags.Locked.jumpLock,
            GameplayTags.Locked.movementLock,
            GameplayTags.StatusEffect.stunned,
            GameplayTags.StatusEffect.frozen,
            GameplayTags.State.hitStun,
            GameplayTags.State.dead
        },
        interruptTags = new List<string>(),
        tagsAddedWhileActive = new List<string>()
    };

    public float Gravity => (2f * jumpHeight) / Mathf.Max(0.0001f, timeToApex * timeToApex);
    public float InitialJumpVelocity => (2f * jumpHeight) / Mathf.Max(0.0001f, timeToApex);
    public bool IsOnCooldown => cooldownTimer > 0f;

    private LocomotionController locomotionController;
    private TagSystem tags;

    private float cooldownTimer;
    private float inputBufferTimer;
    private bool hasBufferedJump;
    private bool hasAppliedActiveTags;

    private void Awake()
    {
        locomotionController = GetComponent<LocomotionController>();
        tags = GetComponent<TagSystem>();
    }

    private void OnEnable()
    {
        if (tags != null)
        {
            tags.onTagAdded += HandleTagAdded;
        }
    }

    private void OnDisable()
    {
        if (tags != null)
        {
            tags.onTagAdded -= HandleTagAdded;
        }
        CleanupActiveState();
        ClearInputBuffer();
    }

    private void OnDestroy()
    {
        CleanupActiveState();
    }

    /// <summary>
    /// Requests a jump. If the character cannot jump on this frame (e.g. slightly airborne before landing),
    /// the request is buffered for <see cref="inputBufferTime"/> seconds.
    /// </summary>
    public void RequestJump()
    {
        if (TryExecuteJump())
        {
            ClearInputBuffer();
            gameObject.GetComponent<Animator>().SetTrigger("Jump");
            return;
        }

        if (inputBufferTime > 0f)
        {
            hasBufferedJump = true;
            inputBufferTimer = inputBufferTime;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= dt;
        }

        if (hasAppliedActiveTags && tagRequirements.ShouldInterrupt(tags))
        {
            CleanupActiveState();
        }

        if (hasBufferedJump)
        {
            inputBufferTimer -= dt;
            if (inputBufferTimer <= 0f)
            {
                ClearInputBuffer();
            }
            else if (TryExecuteJump())
            {
                ClearInputBuffer();
            }
        }
    }

    public bool CanJump()
    {
        if (tags == null || locomotionController == null) return false;
        if (cooldownTimer > 0f) return false;

        // Check blocking tags first
        if (tagRequirements.blockingTags != null && tagRequirements.blockingTags.Count > 0 && tags.hasAny(tagRequirements.blockingTags))
        {
            return false;
        }

        // Ground jump check via TagRequirements
        if (tagRequirements.CanActivate(tags))
        {
            return true;
        }

        // Air jump check if configured with numJumps > 0 while airborne
        if (!tags.has(GameplayTags.State.grounded) && numJumps > 0)
        {
            return tags.getCount(GameplayTags.Counter.countAirJump) < numJumps;
        }

        return false;
    }

    public bool TryExecuteJump()
    {
        if (!CanJump()) return false;

        tagRequirements.ApplyActiveTags(tags);
        hasAppliedActiveTags = true;

        bool isGrounded = tags.has(GameplayTags.State.grounded);
        if (!isGrounded)
        {
            if (tags.getCount(GameplayTags.Counter.countAirJump) < numJumps)
            {
                tags.add(GameplayTags.Counter.countAirJump);
                locomotionController.PerformJump(InitialJumpVelocity, Gravity, clearGroundedState: false);
                if (tags.getCount(GameplayTags.Counter.countAirJump) >= numJumps)
                {
                    tags.add(GameplayTags.Locked.jumpLock);
                }
            }
            else
            {
                tags.add(GameplayTags.Locked.jumpLock);
                CleanupActiveState();
                return false;
            }
        }
        else
        {
            locomotionController.PerformJump(InitialJumpVelocity, Gravity, clearGroundedState: true);
            Debug.Log("Jumped");
        }

        if (cooldown > 0f)
        {
            cooldownTimer = cooldown;
        }

        // Jump is an instant impulse; clean up any active-only tags immediately upon completion
        CleanupActiveState();
        return true;
    }

    private void HandleTagAdded(string addedTag)
    {
        if (hasAppliedActiveTags && tagRequirements.IsInterruptTag(addedTag))
        {
            CleanupActiveState();
        }
    }

    private void CleanupActiveState()
    {
        if (hasAppliedActiveTags)
        {
            tagRequirements.RemoveActiveTags(tags);
            hasAppliedActiveTags = false;
        }
    }

    private void ClearInputBuffer()
    {
        hasBufferedJump = false;
        inputBufferTimer = 0f;
    }
}
