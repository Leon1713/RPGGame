using UnityEngine;

public class PortalCam : MonoBehaviour
{
    public GameObject inPortal;
    public GameObject outPortal;
    public Camera playerCam;


    // Update is called once per frame
    void Update()
    {
        Vector3 playerLocalToInPortal = inPortal.transform.InverseTransformPoint(playerCam.transform.position);
        Vector3 inversePlayerLocalToPortal = Quaternion.Euler(new Vector3(0, 180, 0)) * playerLocalToInPortal;
        transform.position = outPortal.transform.TransformPoint(inversePlayerLocalToPortal);

    }
}
