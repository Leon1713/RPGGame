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
        Vector3 targetVel = (tags.has("state.movement_locked")) ? Vector3.zero : moveDir * data.maxSpeed;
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
        if (isGrounded)
        {
            if (Physics.Raycast(groundCheck.transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 100f, groundLayer))
            {
                slopeNormal = hit.normal;

                if (Vector3.Dot(oldSlopeNormal, slopeNormal) < 0.999f && !isJumping)
                {
                    onEnterSlope();
                }

                oldSlopeNormal = slopeNormal;
            }

        }

        Vector3 slopeMoveDir = Vector3.ProjectOnPlane(moveDir, slopeNormal);
        Vector3 targetVel = (tags.has("state.movement_locked")) ? Vector3.zero : slopeMoveDir * data.maxSpeed;
        Vector3 currentVel = (isGrounded && !isJumping) ? rb.linearVelocity : new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);

        // XZ Axis calculation
        Vector3 VelDif = targetVel - currentVel;
        float accelRate = ((targetVel.sqrMagnitude) > 0.01f) ? data.acceleration : data.deceleration;
        float forceMag = VelDif.magnitude * accelRate;

        Vector3 result = VelDif.normalized * forceMag;

        bool onSlope = isGrounded && !isJumping && Vector3.Angle(Vector3.up, slopeNormal) > 0.1f;
        rb.useGravity = !onSlope;
        rb.AddForce(result, ForceMode.Force);

    }
    private void FixedUpdate()
    {
        isGrounded = isGround();
        checkJump();

        applyCustomGravity();
        applyBufferedForce();
        
        moveSlope(1);

        if (tags.has(GameplayTags.Locked.movementLock))
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);

    }
    private bool isGround()
    {
        if (Physics.CheckSphere(groundCheck.transform.position, 0.1f, groundLayer))
        {
            lastGroundedTime = Time.time;
        }

        if(Time.time - lastGroundedTime <= data.lastGroundBufferTime)
        {
            // cleanse air tags
            tags.removeStack(GameplayTags.Locked.jumpLock);
            tags.removeStack(GameplayTags.Counter.countAirJump);
            
            if (!tags.has("state.grounded"))
            {
                tags.add("state.grounded");
            }
            return true;
        }
        else
        {
            tags.removeStack("state.grounded");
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
        if(Time.time - lastJumpTime <= data.lastJumpBufferTime)
        {
            isJumping = true;
        }
        else
        {
            isJumping = false;
        }
    }
}
