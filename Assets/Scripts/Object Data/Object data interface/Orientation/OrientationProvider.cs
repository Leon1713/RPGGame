using UnityEngine;

[CreateAssetMenu(fileName = "OrientationProvider", menuName = "Scriptable Objects/OrientationProvider")]

// act as the middle man to provides data to orientation
public class OrientationProvider : ScriptableObject
{
    public Quaternion targetRotation;
    public Vector3 lookAtPosition;
    public Vector3 lookAtDirection;

    public void updateOrientation(Vector3 lookAtPosition, Vector3 playerPosition)
    {
        this.lookAtPosition = lookAtPosition;
        this.lookAtDirection = lookAtPosition - playerPosition;
        this.lookAtDirection.y = 0f;

        if(this.lookAtDirection.sqrMagnitude > 0.001f )
        {
            this.lookAtDirection = this.lookAtDirection.normalized;
            targetRotation = Quaternion.LookRotation(this.lookAtDirection);
        }
    }

    public void setExplicitForward(Vector3 direction)
    {
        direction.y = 0;
        if(direction.sqrMagnitude > 0.001f)
        {
            this.lookAtDirection = direction.normalized;
            targetRotation = Quaternion.LookRotation(this.lookAtDirection);
        }
    }
}
