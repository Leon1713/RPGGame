using System.Collections.Generic;
using UnityEngine;

public class SlidingDoor : MonoBehaviour
{
    [Header("Door Settings")]
    public Vector3 openOffset = new Vector3(0, -5, 0);
    public float slideSpeed = 1f;

    [Header("Requirements")]
    public List<L1Brazier> braziers;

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

    public void CheckBraziers()
    {
        foreach (L1Brazier brazier in braziers)
        {
            if (brazier == null || !brazier.IsLit)
            {
                return;
            }
        }

        Open();
    }

    public void Open()
    {
        isOpening = true;
    }
}