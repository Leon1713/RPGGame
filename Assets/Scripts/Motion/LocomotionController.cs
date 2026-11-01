using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(TagSystem))]
public class LocomotionController : MonoBehaviour
{
    public GameObject groundCheck;
    
    [SerializeField]
    Vector3 moveDir; // input from player/AI
    public bool isGrounded; // Whether the character is grounded or not
    public bool isJumping; // Whether player or character initiate jump
    TagSystem tags; // Reference to the TagSystem component
    Rigidbody rb;
    public Rigidbody rigidBody { get { return rb; } }
    Vector3 customGrav = Physics.gravity;

    Vector3 oldSlopeNormal = Vector3.up;

    public LocomotionData data;
    public LayerMask groundLayer;

    [SerializeField]
    public float lastJumpTime; // read player jump buffer time
    public float lastGroundedTime;

    Vector3 bufferedForce = Vector3.zero;
    ForceMode bufferedForceMode = ForceMode.Force;

    public float jumpGroundDelay => (data != null && data.lastJumpBufferTime > 0.01f) ? data.lastJumpBufferTime : 0.2f;

    private void Awake()
    {
        rb = this.GetComponent<Rigidbody>();
        tags = this.GetComponent<TagSystem>();
    }

    public void applyCustomGravity()
    {
        if (!rb.useGravity)
            return;
        // Unity already applies Physics.gravity.y (-9.81), so we add the difference:
        float extraGravity = customGrav.y - Physics.gravity.y;
        rb.AddForce(Vector3.up * extraGravity, ForceMode.Acceleration);
    }

    void resetGravity()
    {
        customGrav = Physics.gravity;
    }

    public void setCustomGravity(Vector3 grav)
    {
        customGrav = grav;
    }

    void onEnterSlope()
    {
        Vector3 zeroY = rb.linearVelocity;
        zeroY.y = 0;
        rb.linearVelocity = zeroY;
    }
    public void setMoveDir(Vector3 mD)
    {
        Vector3 temp = mD.normalized;
        moveDir = temp;
    }

    public void move(float lerpAmount)
    {
        Vector3 targetVel = (tags.has(GameplayTags.Locked.movementLock)) ? Vector3.zero : moveDir * data.maxSpeed;
        Vector3 currentHorizontalVel = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);

        // prevents sliding
        if (targetVel.sqrMagnitude < 0.01f && currentHorizontalVel.sqrMagnitude < 0.01f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        targetVel = Vector3.Lerp(currentHorizontalVel, targetVel, lerpAmount);

        // XZ Axis calculation
        Vector3 VelDif = targetVel - currentHorizontalVel;
        float accelRate = ((targetVel.sqrMagnitude) > 0.01f) ? data.acceleration : data.deceleration;
 
        float forceMag = VelDif.magnitude * accelRate;
        Vector3 result = VelDif.normalized * forceMag;

        rb.AddForce(result, ForceMode.Force);
    }

    public void moveSlope(float LerpAmount)
    {

        Vector3 slopeNormal = Vector3.up;
        bool physicallyGrounded = isGrounded && !isJumping;

        if (physicallyGrounded)
        {
            if (Physics.Raycast(groundCheck.transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 0.4f, groundLayer))
            {
                slopeNormal = hit.normal;

                if (Vector3.Dot(oldSlopeNormal, slopeNormal) < 0.999f)
                {
                    onEnterSlope();
                }

                oldSlopeNormal = slopeNormal;
            }
        }
        else
        {
            oldSlopeNormal = Vector3.up;
        }

        bool onSlope = physicallyGrounded && Vector3.Angle(Vector3.up, slopeNormal) > 0.1f;
        rb.useGravity = !onSlope;

        Vector3 targetVel;
        if (tags.has(GameplayTags.Locked.movementLock))
        {
            targetVel = Vector3.zero;
        }
        else if (onSlope)
        {
            Vector3 slopeMoveDir = Vector3.ProjectOnPlane(moveDir, slopeNormal);
            if (moveDir.sqrMagnitude > 0.001f && slopeMoveDir.sqrMagnitude > 0.001f)
            {
                slopeMoveDir = slopeMoveDir.normalized * moveDir.magnitude;
            }
            targetVel = slopeMoveDir * data.maxSpeed;
        }
        else
        {
            // When not on a slope (flat ground or airborne/jumping), strictly horizontal movement
            targetVel = moveDir * data.maxSpeed;
            targetVel.y = 0f;
        }

        Vector3 currentVel = onSlope ? rb.linearVelocity : new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        // Prevents sliding on flat ground when stationary
        if (!onSlope && targetVel.sqrMagnitude < 0.01f && currentVel.sqrMagnitude < 0.01f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        // Velocity difference calculation
        Vector3 VelDif = targetVel - currentVel;
        float accelRate = ((targetVel.sqrMagnitude) > 0.01f) ? data.acceleration : data.deceleration;
        Vector3 result = VelDif * accelRate;

        rb.AddForce(result, ForceMode.Force);
    }

    private void FixedUpdate()
    {
        checkJump();
        isGrounded = isGround();

        applyCustomGravity();
        applyBufferedForce();
        if(!tags.has(GameplayTags.State.hitStun))
        moveSlope(1);

        if (tags.has(GameplayTags.Locked.movementLock))
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
    }

    private bool isGround()
    {
        if (isJumping || Time.time - lastJumpTime < jumpGroundDelay)
        {
            tags.removeStack(GameplayTags.State.grounded);
            return false;
        }

        if (Physics.CheckSphere(groundCheck.transform.position, 0.1f, groundLayer))
        {
            lastGroundedTime = Time.time;
        }

        float groundBuffer = (data != null) ? data.lastGroundBufferTime : 0.1f;
        if (Time.time - lastGroundedTime <= groundBuffer)
        {
            // cleanse air tags
            tags.removeStack(GameplayTags.Locked.jumpLock);
            tags.removeStack(GameplayTags.Counter.countAirJump);
            
            if (!tags.has(GameplayTags.State.grounded))
            {
                tags.add(GameplayTags.State.grounded);
            }
            return true;
        }
        else
        {
            tags.removeStack(GameplayTags.State.grounded);
            return false;
        }
    }

    public void addImpulseForce(Vector3 forceDir)
    {
        rb.AddForce(forceDir, ForceMode.Impulse);
    }

    public void setForce(Vector3 force, ForceMode forceMode)
    {
        bufferedForce = force;
        bufferedForceMode = forceMode;
    }

    private void applyBufferedForce()
    {
        if(bufferedForce != Vector3.zero)
        {
            rb.AddForce(bufferedForce, bufferedForceMode);
            bufferedForce = Vector3.zero;
            bufferedForceMode = ForceMode.Force;
        }
    }

    void checkJump()
    {
        if (Time.time - lastJumpTime <= jumpGroundDelay)
        {
            isJumping = true;
        }
        else
        {
            isJumping = false;
        }
    }
}
