using UnityEngine;

public class OrientationControllerIK : MonoBehaviour
{
    public Transform aimTransform;

    public float maxRotate;

    public Rigidbody playerrb;

    private Quaternion lookRotation;
    public float angle;

    private void Start()
    {
        lookRotation = Quaternion.identity;
    }
    private void Update()
    {
        Vector3 aimDir = aimTransform.position - transform.position;
        aimDir = Vector3.ProjectOnPlane(aimDir, Vector3.up);
        angle = Vector3.SignedAngle(transform.forward, aimDir, Vector3.up);

        Vector3 currVelOfPlayer = playerrb.linearVelocity;
        currVelOfPlayer = Vector3.ProjectOnPlane(currVelOfPlayer, Vector3.up);
        currVelOfPlayer = currVelOfPlayer.normalized;
        if (currVelOfPlayer.magnitude < 0.1f)
        {
            if (Mathf.Abs(angle) > maxRotate)
            {
                lookRotation = Quaternion.LookRotation(aimDir);
            }
            else
            {
                lookRotation = Quaternion.identity;
            }
        }
        else
        {
            if (Vector3.Dot(aimDir, currVelOfPlayer) < 0)
            {
                lookRotation = Quaternion.LookRotation(-currVelOfPlayer);
            }
            else
            {
                lookRotation = Quaternion.LookRotation(currVelOfPlayer);
            }
        }

        if (lookRotation != Quaternion.identity)
        {
            transform.rotation = lookRotation;
        }

        Debug.DrawRay(transform.position, transform.forward, Color.yellow);
        Debug.DrawRay(transform.position, aimDir, Color.red);
    }
}
