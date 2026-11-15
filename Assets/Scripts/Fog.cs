using UnityEngine;

public class Fog : MonoBehaviour
{
    public float minX, maxX, minZ, maxZ;
    Material mat;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mat = GetComponent<Renderer>().material;
        mat.SetFloat("_minX", minX);
        mat.SetFloat("_maxX", maxX);
        mat.SetFloat("_minZ", minZ);
        mat.SetFloat("_maxZ", maxZ);

    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private void OnDestroy()
    {
        Object.Destroy(mat);
    }
}
