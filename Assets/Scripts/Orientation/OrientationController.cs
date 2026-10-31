using UnityEngine;

// rotate entire body follows cursor
public class OrientationController : MonoBehaviour
{
    public OrientationProvider orientationProvider;
    public GameObject target;

    public bool isRotateWithAim;

    Vector3 forward, right, moveForward, moveRight;

    private void Start()
    {
        updateRightAndForward();
    }

    private void Update()
    {
        updateRightAndForward();
        if(isRotateWithAim)
        target.transform.rotation = orientationProvider.targetRotation;

    }
    void updateRightAndForward()
    {
        forward = orientationProvider.lookAtDirection;
        right = Vector3.Cross(Vector3.up, forward);
    }

    void updateRightAndForwardMove(bool global = false)
    {
        if(global)
        {
            moveRight = Vector3.right;
            moveForward = Vector3.forward;
        }
        else
        {
            moveRight = right;
            moveForward = forward;
        }
    }

    public Vector3 getForward()
    {
        return forward;
    }

    public Vector3 getRight()
    {
        return right;
    }

}
