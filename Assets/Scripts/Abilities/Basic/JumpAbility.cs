using UnityEngine;

[CreateAssetMenu(fileName = "Jump", menuName = "Scriptable Objects/Ability/Jump")]
public class JumpAbility : AbilitySO
{
    public int numJumps = 1;
    public float jumpHeight = 2.0f;
    public float timeToApex = 0.4f;
    // Helper properties:
    public float Gravity => (2f * jumpHeight) / (timeToApex * timeToApex);
    public float InitialJumpVelocity => (2f * jumpHeight) / timeToApex;
    public override void onActivate(AbilityPayload payload)
    {
        LocomotionController locomotionController = payload.Motor;
        TagSystem tagSystem = payload.Tags;

        locomotionController.setCustomGravity(Vector3.down * Gravity);
        
        if(!tagSystem.has(GameplayTags.State.grounded)) // air jump
        {
            if (tagSystem.getCount(GameplayTags.Counter.countAirJump) < numJumps)
            {
                tagSystem.add(GameplayTags.Counter.countAirJump);
                Jump(locomotionController);
            }
            else
            {
                tagSystem.add(GameplayTags.Locked.jumpLock);
            }
        }
        else
        {
            Jump(locomotionController);
            Debug.Log("Jumped");
            locomotionController.lastGroundedTime = float.NegativeInfinity;
            locomotionController.isGrounded = false;
            tagSystem.removeStack(GameplayTags.State.grounded);
        }
    }

    public void Jump(LocomotionController locomotionController)
    {
        float velDifY = InitialJumpVelocity - locomotionController.rigidBody.linearVelocity.y;
        locomotionController.setForce(Vector3.up * velDifY, ForceMode.Impulse);
        locomotionController.lastJumpTime = Time.time;
        locomotionController.isJumping = true;
    }
}
