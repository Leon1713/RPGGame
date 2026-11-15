using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(TagSystem))]
public class LocomotionController : MonoBehaviour, IKnockbackable
{
    public GameObject groundCheck;
    
    [SerializeField]
    Vector3 moveDir; // input from player/AI
    public bool isGrounded; // Whether the character is grounded or not
    public bool isJumping; // Whether player or character initiate jump
    public bool isMoving;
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

    // Ice: 0 = normal ground, 1 = full ice. Persists while airborne (last surface stood on).
    [SerializeField]
    float iceFactor;
    public float IceFactor => iceFactor;
    public bool isOnIce => isGrounded && iceFactor > 0.01f;
    Collider lastSurfaceCollider;
    IceSurface lastIceSurface;

    private Vector3 platformVelocity = Vector3.zero;
    private Vector3 lastPlatformVelocity = Vector3.zero;
    private Vector3 activePlatformVelocity = Vector3.zero;

    public void SetPlatformVelocity(Vector3 velocity)
    {
        platformVelocity = velocity;
    }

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
        Vector3 platformHorizVel = new Vector3(activePlatformVelocity.x, 0f, activePlatformVelocity.z);
        Vector3 currentHorizontalVel = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z) - platformHorizVel;

        // prevents sliding
        if (targetVel.sqrMagnitude < 0.01f && currentHorizontalVel.sqrMagnitude < 0.01f)
        {
            rb.linearVelocity = new Vector3(platformHorizVel.x, rb.linearVelocity.y, platformHorizVel.z);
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
                updateSurface(hit.collider);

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
        updateIceTag();

        // Ice handling (blended by iceFactor). Airborne keeps the last surface's traction if configured.
        float ice = (physicallyGrounded || data.iceAffectsAirControl) ? iceFactor : 0f;
        float maxSpeed = data.maxSpeed * Mathf.Lerp(1f, data.iceMaxSpeedMultiplier, ice);
        float acceleration = data.acceleration * Mathf.Lerp(1f, data.iceAccelerationMultiplier, ice);
        float deceleration = data.deceleration * Mathf.Lerp(1f, data.iceDecelerationMultiplier, ice);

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
            targetVel = slopeMoveDir * maxSpeed;
        }
        else
        {
            // When not on a slope (flat ground or airborne/jumping), strictly horizontal movement
            targetVel = moveDir * maxSpeed;
            targetVel.y = 0f;
        }

        // Icy slopes: gravity pulls the character downhill (gravity is disabled on slopes otherwise)
        if (onSlope && ice > 0.01f && data.iceSlopeGravityScale > 0f)
        {
            Vector3 downhillAccel = Vector3.ProjectOnPlane(customGrav, slopeNormal);
            if (downhillAccel.sqrMagnitude > 0.0001f)
            {
                float downhillSpeed = Vector3.Dot(rb.linearVelocity, downhillAccel.normalized);
                float speedFalloff = Mathf.Clamp01(1f - downhillSpeed / Mathf.Max(0.01f, data.iceMaxSlideSpeed));
                rb.AddForce(downhillAccel * (data.iceSlopeGravityScale * ice * speedFalloff), ForceMode.Acceleration);
            }
        }

        Vector3 platformHorizVel = new Vector3(activePlatformVelocity.x, 0f, activePlatformVelocity.z);
        Vector3 currentVel = onSlope
            ? (rb.linearVelocity - activePlatformVelocity)
            : (new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z) - platformHorizVel);

        // Prevents sliding on flat ground when stationary
        if (!onSlope && targetVel.sqrMagnitude < 0.01f && currentVel.sqrMagnitude < 0.01f)
        {
            float velY = (physicallyGrounded && Mathf.Abs(activePlatformVelocity.y) > 0.0001f)
                ? activePlatformVelocity.y
                : rb.linearVelocity.y;
            rb.linearVelocity = new Vector3(platformHorizVel.x, velY, platformHorizVel.z);
            return;
        }

        Vector3 desiredVel = targetVel;
        targetVel = Vector3.Lerp(currentVel, targetVel, LerpAmount);
        // Velocity difference calculation
        Vector3 VelDif = targetVel - currentVel;
        // On ice, choose accel/decel from the intended (un-lerped) velocity so releasing input uses ice deceleration
        Vector3 rateRef = (ice > 0.01f) ? desiredVel : targetVel;
        float accelRate = ((rateRef.sqrMagnitude) > 0.01f) ? acceleration : deceleration;
        Vector3 result = VelDif * accelRate;

        rb.AddForce(result, ForceMode.Force);

        if (physicallyGrounded && Mathf.Abs(activePlatformVelocity.y) > 0.0001f)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, activePlatformVelocity.y, rb.linearVelocity.z);
        }
    }

    void updateSurface(Collider col)
    {
        if (col != lastSurfaceCollider)
        {
            lastSurfaceCollider = col;
            lastIceSurface = (col != null) ? col.GetComponentInParent<IceSurface>() : null;
        }

        iceFactor = evaluateIce(col);
    }

    float evaluateIce(Collider col)
    {
        if (col == null || col.isTrigger)
            return 0f;

        if (lastIceSurface != null && lastIceSurface.enabled)
            return Mathf.Clamp01(lastIceSurface.slipperiness);

        PhysicsMaterial mat = col.sharedMaterial;
        if (data.detectIceByFriction && mat != null && mat.dynamicFriction <= data.iceFrictionThreshold)
            return 1f;

        return 0f;
    }

    void updateIceTag()
    {
        bool onIce = isOnIce;
        bool hasTag = tags.has(GameplayTags.State.onIce);
        if (onIce && !hasTag)
            tags.add(GameplayTags.State.onIce);
        else if (!onIce && hasTag)
            tags.removeStack(GameplayTags.State.onIce);
    }

    private void FixedUpdate()
    {
        if (tags.has(GameplayTags.State.dead))
            return;

        checkJump();
        isGrounded = isGround();

        if(moveDir == Vector3.zero)
        {
            isMoving = false;
        }
        else
        {
            isMoving = true;
        }

        activePlatformVelocity = (isGrounded && !isJumping) ? platformVelocity : Vector3.zero;
        if (isGrounded && !isJumping)
        {
            Vector3 platformDelta = activePlatformVelocity - lastPlatformVelocity;
            if (platformDelta.sqrMagnitude > 0.000001f)
            {
                rb.linearVelocity += new Vector3(platformDelta.x, 0f, platformDelta.z);
            }
        }

        applyCustomGravity();
        applyBufferedForce();
        if(!tags.has(GameplayTags.State.hitStun))
        moveSlope(1.0f);

        // On ice, locked movement keeps sliding (decelerated by moveSlope) instead of stopping dead
        bool slideLocked = data.iceSlideWhileLocked && iceFactor > 0.01f && !tags.has(GameplayTags.State.hitStun);
        if (tags.has(GameplayTags.Locked.movementLock) && !slideLocked)
            rb.linearVelocity = new Vector3(activePlatformVelocity.x, rb.linearVelocity.y, activePlatformVelocity.z);

        lastPlatformVelocity = activePlatformVelocity;
        platformVelocity = Vector3.zero;
    }

    private bool isGround()
    {
        if (isJumping || Time.time - lastJumpTime < jumpGroundDelay)
        {
            tags.removeStack(GameplayTags.State.grounded);
            return false;
        }

        if (Physics.CheckSphere(groundCheck.transform.position, 0.1f, groundLayer, QueryTriggerInteraction.Ignore))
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

    public Vector3 Velocity => rb != null ? rb.linearVelocity : Vector3.zero;

    public void ApplyKnockback(Vector3 velocityChange)
    {
        setForce(velocityChange, ForceMode.VelocityChange);
    }

    /// <summary>
    /// Applies jump gravity and vertical jump impulse while updating ground/jump buffer state.
    /// </summary>
    public void PerformJump(float initialJumpVelocity, float gravity, bool clearGroundedState = true)
    {
        setCustomGravity(Vector3.down * gravity);
        float currentVelY = rb != null ? rb.linearVelocity.y : 0f;
        float velDifY = initialJumpVelocity - currentVelY;
        setForce(Vector3.up * velDifY, ForceMode.Impulse);
        lastJumpTime = Time.time;
        isJumping = true;

        if (clearGroundedState)
        {
            lastGroundedTime = float.NegativeInfinity;
            isGrounded = false;
            tags?.removeStack(GameplayTags.State.grounded);
        }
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

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.purple;
        Gizmos.DrawLine(this.gameObject.transform.position, this.gameObject.transform.position + this.gameObject.transform.forward.normalized * 10f);
    }
}
