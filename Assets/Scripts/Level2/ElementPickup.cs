using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Collectable element orb. Touching it unlocks the element on the player's ElementSystem
/// (and equips it). In Level 2 it is sealed inside a MeltableIceBlock so the player must melt it with fire first.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ElementPickup : MonoBehaviour
{
    public string elementTag = GameplayTags.Element.frost;
    public bool autoEquip = true;
    [TextArea]
    public string pickupMessage = "You absorbed the ICE element!\nPress 3 or Q to switch to it. Strike water with FROST to freeze it.";

    [Header("Idle animation")]
    public float spinSpeed = 90f;
    public float bobHeight = 0.2f;
    public float bobSpeed = 2f;

    [Header("Seal")]
    [Tooltip("Optional: the orb can't be collected until this ice block is melted")]
    public MeltableIceBlock sealedBy;

    [Header("Optional")]
    public GameObject collectVFX;
    public UnityEvent onCollected;

    Vector3 basePos;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Start() { basePos = transform.position; }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    void OnTriggerEnter(Collider other) { TryCollect(other); }

    // also checked every physics step, so a player already touching the orb collects it the moment the seal melts
    void OnTriggerStay(Collider other) { TryCollect(other); }

    void TryCollect(Collider other)
    {
        if (sealedBy != null && !sealedBy.IsMelted) return;

        ElementSystem es = other.GetComponentInParent<ElementSystem>();
        if (es == null) return;

        es.learnElement(elementTag);
        if (autoEquip) es.switchElement(elementTag);

        if (!string.IsNullOrEmpty(pickupMessage)) Level2HUD.Show(pickupMessage, 5f);
        if (collectVFX != null) Instantiate(collectVFX, transform.position, Quaternion.identity);
        GameAudioManager.PlayOrbCollect();
        onCollected.Invoke();
        gameObject.SetActive(false);
    }
}
