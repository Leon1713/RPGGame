using System.Collections.Generic;
using UnityEngine;

public class SlidingDoor : MonoBehaviour
{
    [Header("Door Settings")]
    public Vector3 openOffset = new Vector3(0, -5, 0);   // how far to slide
    public float slideSpeed = 1f;

    [Header("Requirements")]
    public List<L1Brazier> braziers; // Drag all 3 braziers here in the Inspector

    Vector3 closedPos;
    Vector3 openPos;
    bool isOpening;

    void Start()
    {
        closedPos = transform.position;
        openPos = closedPos + openOffset;
    }

    void Update()
    {
        if (isOpening)
        {
            transform.position = Vector3.MoveTowards(transform.position, openPos, slideSpeed * Time.deltaTime);
        }
    }

    // Hook this up to each brazier's OnLit event
    public void CheckBraziers()
    {
        foreach (L1Brazier brazier in braziers)
        {
            if (brazier == null || !brazier.IsLit)
            {
                return; // At least one brazier is still out, so stop here
            }
        }

        Open(); // All braziers are lit!
    }

    public void Open()
    {
        isOpening = true;
    }
}