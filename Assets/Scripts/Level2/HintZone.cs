using UnityEngine;

/// <summary>Shows a tutorial message on the HUD when the player enters.</summary>
[RequireComponent(typeof(Collider))]
public class HintZone : MonoBehaviour
{
    [TextArea(2, 4)] public string message;
    public float duration = 4f;
    public bool onlyOnce = true;
    bool shown;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (shown && onlyOnce) return;
        if (other.GetComponentInParent<InputBroker>() == null) return;
        shown = true;
        Level2HUD.Show(message, duration);
    }
}
