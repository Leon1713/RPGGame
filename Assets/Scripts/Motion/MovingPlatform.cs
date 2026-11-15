using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody))]
public class MovingPlatform : MonoBehaviour
{
    public Vector3 chainReturn;

    public bool isPartOfChain;
    int previousDirCache;
    private float dx, dy, dz;
    public bool isPowered;

    public bool onlyWaitStartEnd;

    public int startIndex;
    public int endIndex;
    Transform target;
    public Transform[] waypoints;

    public List<Transform> entityList;

    public MovingPlatform[] platformChain; // just for fun

    Rigidbody rb;
    private LocomotionController entityMotor;
    private Rigidbody entityRb;

    public float speed;

    public float waitBeforeChangeInSecond;
    public float waitTimer;

    int current;

    int direction = 1;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        chainReturn = this.transform.position;
        entityList = new List<Transform>();
        waitTimer = waitBeforeChangeInSecond;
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

        previousDirCache = direction;
    }

    public void carry(bool x = true, bool y = true, bool z = true)
    {
        if (entityList.Count == 0)
        {
            entityMotor = null;
            entityRb = null;
            return;
        }

        Vector3 posDelta = new Vector3(x ? dx : 0f, y ? dy : 0f, z ? dz : 0f);
        Vector3 platformVel = Time.fixedDeltaTime > 0f ? posDelta / Time.fixedDeltaTime : Vector3.zero;

        foreach(Transform entity in entityList)
        {
            if (entity != null && entity.TryGetComponent(out LocomotionController motor))
            {
                motor.SetPlatformVelocity(platformVel);
            }
            else
            {
                if (entity != null)
                {
                   if(entity.TryGetComponent(out Rigidbody eb))
                    {
                        entityRb = eb;
                    }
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
    }

    public void moveTowards(Vector3 pos)
    {
        if (!isPowered && !isPartOfChain)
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
        if (!isPowered && !isPartOfChain)
        {
            dx = 0f;
            dy = 0f;
            dz = 0f;
        }
        else
        {
            foreach(MovingPlatform p in platformChain)
            {
                p.isPowered = isPowered;
            }
        }
    }

    private void FixedUpdate()
    {
        if (!isPowered && !isPartOfChain)
            return;
        else if(!isPowered)
        {
            moveTowards(chainReturn);
            carry();
            return;
        }
        if (waypoints != null && waypoints.Length > 0 && target != null)
        {
            if (Vector3.Distance(rb.position, target.position) < 0.05f)
            {
                if (direction != 0)
                    previousDirCache = direction;

                if (!onlyWaitStartEnd)
                {
                    direction = 0;
                    if (waitTimer > 0)
                    {
                        waitTimer -= Time.fixedDeltaTime;
                        return;
                    }
                    else
                    {
                        waitTimer = waitBeforeChangeInSecond;
                    }
                }
                else if(onlyWaitStartEnd)
                {
                    if (waypoints[startIndex] == target || waypoints[endIndex] == target)
                    {
                        direction = 0;
                        if (waitTimer > 0)
                        {
                            waitTimer -= Time.fixedDeltaTime;
                            return;
                        }
                        else
                        {
                            waitTimer = waitBeforeChangeInSecond;

                        }
                    }
                }
                direction = previousDirCache;

                if(current == waypoints.Length - 1)
                {
                    direction = -1;
                }
                else if(current == 0)
                {
                    direction = 1;
                }
                if(waypoints.Length > 1)
                {
                    current += direction;
                    target = waypoints[current];
                }
            }
            moveTowards(target.position);
        }
        carry();
    }

    private void OnTriggerEnter(Collider other)
    {
        if(entityList.IndexOf(other.gameObject.transform) == -1 && other.TryGetComponent<LocomotionController>(out LocomotionController controller))
        {
            entityList.Add(other.gameObject.transform);
        }
    }

    private void OnTriggerStay(Collider other)
    {
    }

    private void TryAttachEntity(Collider other)
    {
        
    }

    private void OnTriggerExit(Collider other)
    {
        if(entityList.IndexOf(other.gameObject.transform) > -1)
        {
            entityList.Remove(other.gameObject.transform);
        }
    }

    private void OnDrawGizmos()
    {
        if (waypoints.Length <= 0)
            return;

        foreach(Transform t in waypoints)
        {
            MeshFilter meshFilter = GetComponentInParent<MeshFilter>();

            if (meshFilter == null || meshFilter.sharedMesh == null)
                return;

            Gizmos.color = Color.green;
            Gizmos.matrix = t.localToWorldMatrix;

            Gizmos.DrawWireMesh(meshFilter.sharedMesh);
        }
        
    }
}
