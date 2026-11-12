using UnityEngine;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody))]
public class MovingPlatform : MonoBehaviour
{
    private float dx, dy, dz;
    public bool isPowered;
    Transform target;
    public Transform[] waypoints;

    public Transform entity;
    Rigidbody rb;
    private LocomotionController entityMotor;
    private Rigidbody entityRb;

    public float speed;

    int current;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (waypoints != null && waypoints.Length > 0)
        {
            Transform nearest = waypoints[0];
            for (int i = 0; i < waypoints.Length; ++i)
            {
                if (Vector3.Distance(nearest.position, rb.position) > Vector3.Distance(waypoints[i].position, rb.position))
                {
                    nearest = waypoints[i];
                    current = i;
                }
            }
            target = nearest;
        }
        foreach(Transform t in waypoints)
        {
            t.parent = null;
        }
    }

    public void carry(bool x = true, bool y = true, bool z = true)
    {
        if (entity == null)
            return;

        Vector3 posDelta = new Vector3(x ? dx : 0f, y ? dy : 0f, z ? dz : 0f);
        Vector3 platformVel = Time.fixedDeltaTime > 0f ? posDelta / Time.fixedDeltaTime : Vector3.zero;

        if (entityMotor == null && entity != null)
        {
            entity.TryGetComponent(out entityMotor);
        }

        if (entityMotor != null)
        {
            entityMotor.SetPlatformVelocity(platformVel);
        }
        else
        {
            if (entityRb == null && entity != null)
            {
                entity.TryGetComponent(out entityRb);
            }
            if (entityRb != null)
            {
                if (entityRb.isKinematic)
                {
                    entityRb.MovePosition(entityRb.position + posDelta);
                }
                else
                {
                    entityRb.linearVelocity = new Vector3(
                        x ? platformVel.x : entityRb.linearVelocity.x,
                        y && Mathf.Abs(platformVel.y) > 0.0001f ? platformVel.y : entityRb.linearVelocity.y,
                        z ? platformVel.z : entityRb.linearVelocity.z);
                }
            }
        }
    }

    public void moveTowards(Vector3 pos)
    {
        if (!isPowered)
        {
            dx = 0f;
            dy = 0f;
            dz = 0f;
            return;
        }
        Vector3 currentPos = rb.position;
        Vector3 newTarget = Vector3.MoveTowards(currentPos, pos, speed * Time.fixedDeltaTime);
        dx = newTarget.x - currentPos.x;
        dy = newTarget.y - currentPos.y;
        dz = newTarget.z - currentPos.z;
        rb.MovePosition(newTarget);
    }

    private void Update()
    {
        if (!isPowered)
        {
            dx = 0f;
            dy = 0f;
            dz = 0f;
        }
    }

    private void FixedUpdate()
    {
        if (waypoints != null && waypoints.Length > 0 && target != null)
        {
            if (Vector3.Distance(rb.position, target.position) < 0.05f)
            {
                current = (current + 1) % waypoints.Length;
                target = waypoints[current];
            }
            moveTowards(target.position);
        }
        carry();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (entity == null)
        {
            TryAttachEntity(other);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (entity == null)
        {
            TryAttachEntity(other);
        }
    }

    private void TryAttachEntity(Collider other)
    {
        if (other.gameObject.TryGetComponent<LocomotionController>(out LocomotionController motor))
        {
            entity = other.transform;
            entityMotor = motor;
            entityRb = motor.rigidBody != null ? motor.rigidBody : other.GetComponent<Rigidbody>();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (entity != null && entity.gameObject == other.gameObject)
        {
            entity = null;
            entityMotor = null;
            entityRb = null;
        }
    }
}
