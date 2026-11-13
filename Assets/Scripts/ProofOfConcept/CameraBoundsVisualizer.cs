using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraBoundsVisualizer : MonoBehaviour
{
    [Header("Projection Plane")]
    [Tooltip("The Y height of the ground plane where bounds are projected.")]
    public float groundHeight = 0f;

    [Header("Map Zone Boundaries (Optional)")]
    public bool showZoneBounds = true;
    public float minX = -50f;
    public float maxX = 50f;
    public float minZ = -50f;
    public float maxZ = 50f;

    [Header("Gizmo Colors")]
    public Color cameraBoundsColor = Color.yellow;
    public Color zoneBoundsColor = Color.red;

    private Camera cam;

    void OnDrawGizmos()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) return;

        Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, groundHeight, 0f));

        // Project the 4 screen corners onto the ground plane
        bool hitBL = TryGetPlanePoint(groundPlane, new Vector2(0f, 0f), out Vector3 bl);
        bool hitBR = TryGetPlanePoint(groundPlane, new Vector2(1f, 0f), out Vector3 br);
        bool hitTR = TryGetPlanePoint(groundPlane, new Vector2(1f, 1f), out Vector3 tr);
        bool hitTL = TryGetPlanePoint(groundPlane, new Vector2(0f, 1f), out Vector3 tl);

        // Draw the projected camera view (yellow trapezoid)
        if (hitBL && hitBR && hitTR && hitTL)
        {
            Gizmos.color = cameraBoundsColor;
            Gizmos.DrawLine(bl, br);
            Gizmos.DrawLine(br, tr);
            Gizmos.DrawLine(tr, tl);
            Gizmos.DrawLine(tl, bl);

            // Draw faint rays from the camera lens to each ground corner
            Gizmos.color = new Color(cameraBoundsColor.r, cameraBoundsColor.g, cameraBoundsColor.b, 0.25f);
            Vector3 camPos = transform.position;
            Gizmos.DrawLine(camPos, bl);
            Gizmos.DrawLine(camPos, br);
            Gizmos.DrawLine(camPos, tr);
            Gizmos.DrawLine(camPos, tl);
        }

        // Draw the map zone rectangle (red box)
        if (showZoneBounds)
        {
            Gizmos.color = zoneBoundsColor;
            Vector3 center = new Vector3((minX + maxX) * 0.5f, groundHeight, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(maxX - minX, 0.05f, maxZ - minZ);
            Gizmos.DrawWireCube(center, size);
        }
    }

    private bool TryGetPlanePoint(Plane plane, Vector2 viewportCoord, out Vector3 hitPoint)
    {
        Ray ray = cam.ViewportPointToRay(viewportCoord);
        if (plane.Raycast(ray, out float distance))
        {
            hitPoint = ray.GetPoint(distance);
            return true;
        }
        hitPoint = Vector3.zero;
        return false;
    }
}