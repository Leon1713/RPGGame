using UnityEngine;

public class LogoBob : MonoBehaviour
{
    public float distance = 12f;
    public float speed = 1.5f;

    RectTransform rect;
    Vector2 startPos;

    void Start()
    {
        rect = GetComponent<RectTransform>();
        startPos = rect.anchoredPosition;
    }

    void Update()
    {
        float offset = Mathf.Sin(Time.unscaledTime * speed) * distance;
        rect.anchoredPosition = startPos + new Vector2(0f, offset);
    }
}