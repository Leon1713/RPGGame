using UnityEngine;

// rotate entire body follows cursor
public class OrientationController : MonoBehaviour
{
    public OrientationProvider orientationProvider;
    public GameObject target;

    Vector3 forward, right;

    private void Start()
    {
        updateRightAndForward();
    }

    private void Update()
    {
        updateRightAndForward();
        target.transform.rotation = orientationProvider.targetRotation;

    }
    void updateRightAndForward()
    {
        forward = orientationProvider.lookAtDirection;
        right = Vector3.Cross(Vector3.up, forward);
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
