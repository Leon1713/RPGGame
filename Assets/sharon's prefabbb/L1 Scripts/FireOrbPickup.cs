using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Fire element orb pickup. Touching it unlocks + equips Fire on the player's ElementSystem.
/// </summary>
[RequireComponent(typeof(Collider))]
public class FireOrbPickup : MonoBehaviour
{
    [Header("Element")]
    public string elementTag = GameplayTags.Element.fire;
    public bool autoEquip = true;

    [Header("Pickup message")]
    [TextArea]
    public string pickupMessage = "You absorbed the FIRE element!\nPress 1 or Q to switch to it.\nHold LMB to emit a fire beam.";

    [Header("Idle animation")]
    public float spinSpeed = 90f;
    public float bobHeight = 0.2f;
    public float bobSpeed = 2f;

    [Header("Optional")]
    public GameObject collectVFX;
    public AudioClip collectSfx;
    public UnityEvent onCollected;

    Vector3 basePos;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Start()
    {
        basePos = transform.position;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    void OnTriggerEnter(Collider other) { TryCollect(other); }
    void OnTriggerStay(Collider other)  { TryCollect(other); }

    void TryCollect(Collider other)
    {
        ElementSystem es = other.GetComponentInParent<ElementSystem>();
        if (es == null) return;

        es.learnElement(elementTag);
        if (autoEquip) es.switchElement(elementTag);

        ShowPickupMessage();

        if (collectVFX != null)
            Instantiate(collectVFX, transform.position, Quaternion.identity);

        if (collectSfx != null)
            AudioSource.PlayClipAtPoint(collectSfx, transform.position);

        GameAudioManager.PlayOrbCollect();
        onCollected.Invoke();
        gameObject.SetActive(false);
    }

    void ShowPickupMessage()
    {
        if (string.IsNullOrEmpty(pickupMessage)) return;

        if (Zone1HUD.Instance != null)        Zone1HUD.ShowToast(pickupMessage, 5f);
        else if (Level2HUD.Instance != null)  Level2HUD.Show(pickupMessage, 5f);
        else                                  Debug.Log("[FireOrbPickup] " + pickupMessage);
    }
}
