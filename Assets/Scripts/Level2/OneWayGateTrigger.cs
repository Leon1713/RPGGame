using UnityEngine;

/// <summary>
/// Put just past the gate. When the player walks through, the gate slams shut behind them for good,
/// so the only way left is forward into the portal.
/// </summary>
[RequireComponent(typeof(Collider))]
public class OneWayGateTrigger : MonoBehaviour
{
    public PuzzleGate gate;
    public float closeDuration = 0.5f;
    [TextArea] public string message = "The gate slams shut behind you!\nThe only way is forward.";
    bool used;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (used || gate == null || !gate.IsOpen) return;
        if (other.GetComponentInParent<InputBroker>() == null) return;
        used = true;
        gate.SealShut(closeDuration);
        if (!string.IsNullOrEmpty(message)) Level2HUD.Show(message, 3f);
    }
}
