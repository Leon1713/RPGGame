using UnityEngine;

public class LavaFlow : MonoBehaviour
{
    public float speedX = 0.03f;
    public float speedY = 0.01f;

    private Renderer lavaRenderer;

    void Start()
    {
        lavaRenderer = GetComponent<Renderer>();
    }

    void Update()
    {
        Vector2 offset = new Vector2(
            Time.time * speedX,
            Time.time * speedY
        );

        lavaRenderer.material.SetVector("_TextureOffset", offset);    
    }
}