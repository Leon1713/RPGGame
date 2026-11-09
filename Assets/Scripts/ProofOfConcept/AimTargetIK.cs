using UnityEngine;

public class AimTargetIK : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Camera cam;
    public GameObject target;
    public GameObject player;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0f, player.transform.position.y, 0f));

        if(plane.Raycast(ray, out float enterDist))
        {
            Vector3 worldHitPoint = ray.GetPoint(enterDist);
            target.transform.position = worldHitPoint;
        }


    }
}
