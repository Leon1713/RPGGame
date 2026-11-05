using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small HUD for Level 2: shows the equipped element and pop-up tutorial/toast messages.
/// Any script can call Level2HUD.Show("text").
/// </summary>
public class Level2HUD : MonoBehaviour
{
    public static Level2HUD Instance { get; private set; }

    public TMP_Text elementLabel;
    public TMP_Text toastLabel;
    public Image elementIcon;

    [Header("Element icons (optional)")]
    public Sprite noneIcon;
    public Sprite fireIcon;
    public Sprite frostIcon;
    public Sprite thunderIcon;

    public ElementSystem playerElements;

    Coroutine toastRoutine;
    string lastElement;

    void Awake()
    {
        Instance = this;
        if (toastLabel != null) toastLabel.text = "";
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        if (playerElements == null) playerElements = FindFirstObjectByType<ElementSystem>();
    }

    void Update()
    {
        if (playerElements == null) return;
        string e = playerElements.currentSelectedElement;
        if (e == lastElement) return;
        lastElement = e;
        if (elementLabel != null) elementLabel.text = "Element: " + Pretty(e) + "   [Q] cycle  [1-4] select";
        if (elementIcon != null)
        {
            Sprite s = IconFor(e);
            elementIcon.sprite = s;
            elementIcon.enabled = s != null;
        }
    }

    public static void Show(string message, float duration = 4f)
    {
        if (Instance == null || Instance.toastLabel == null)
        {
            Debug.Log("[Level2] " + message);
            return;
        }
        if (Instance.toastRoutine != null) Instance.StopCoroutine(Instance.toastRoutine);
        Instance.toastRoutine = Instance.StartCoroutine(Instance.Toast(message, duration));
    }

    IEnumerator Toast(string message, float duration)
    {
        toastLabel.text = message;
        toastLabel.alpha = 1f;
        yield return new WaitForSeconds(duration);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.5f;
            toastLabel.alpha = 1f - t;
            yield return null;
        }
        toastLabel.text = "";
        toastRoutine = null;
    }

    Sprite IconFor(string e)
    {
        switch (e)
        {
            case GameplayTags.Element.fire: return fireIcon;
            case GameplayTags.Element.frost: return frostIcon;
            case GameplayTags.Element.thunder: return thunderIcon;
            default: return noneIcon;
        }
    }

    public static string Pretty(string e)
    {
        switch (e)
        {
            case GameplayTags.Element.fire: return "<color=#FF7A30>FIRE</color>";
            case GameplayTags.Element.frost: return "<color=#7FDBFF>FROST</color>";
            case GameplayTags.Element.thunder: return "<color=#FFE15A>THUNDER</color>";
            default: return "NONE";
        }
    }
}
