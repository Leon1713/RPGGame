using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(TagSystem))]
public class LocomotionController : MonoBehaviour
{
    public GameObject groundCheck;
    [SerializeField]
    Vector3 moveDir; // input from player/AI
    bool grounded; // Whether the character is grounded or not
    TagSystem tags; // Reference to the TagSystem component
    Rigidbody rb;

    public LocomotionData data;
    public LayerMask groundLayer;

    [SerializeField]
    private float lastJumpTime;
    private float lastGroundedTime; // < 0 in air, >= 0 grounded

    private void Awake()
    {
        rb = this.GetComponent<Rigidbody>();
        tags = this.GetComponent<TagSystem>();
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

    private void FixedUpdate()
    {
        if (tags.has("state.movement_locked"))
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);

        move(1);
    }
    public void jump()
    {
        float dForce = Mathf.Abs(data.jumpForce - rb.linearVelocity.y);
        addImpulseForce(Vector3.up * data.jumpForce);
    }
    public bool isGround()
    {
        if (Physics.CheckSphere(groundCheck.transform.position, 0.1f, groundLayer))
        {
            if (!tags.has("state.grounded"))
            {
                tags.add("state.grounded");
            }
            lastGroundedTime = data.lastGroundBufferTime;
            return true;
        }
        tags.removeStack("state.grounded");
        return false;
    }
    public void addImpulseForce(Vector3 forceDir)
    {
        rb.AddForce(forceDir, ForceMode.Impulse);
    }
}
