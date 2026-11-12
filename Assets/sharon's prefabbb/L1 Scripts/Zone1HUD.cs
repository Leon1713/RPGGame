using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal HUD for Zone 1 (tutorial area).
/// Combines the Level2HUD pattern (element label + toast) with fade-out control hints.
/// Any script can call Zone1HUD.ShowToast("..."), Zone1HUD.SetObjective("..."),
/// Zone1HUD.OnMoveUsed(), Zone1HUD.OnAttackUsed(), etc.
/// </summary>
public class Zone1HUD : MonoBehaviour
{
    public static Zone1HUD Instance { get; private set; }

    [Header("UI Elements")]
    public TMP_Text elementLabel;
    public TMP_Text objectiveLabel;
    public TMP_Text toastLabel;
    public TMP_Text hintsLabel;          // single text element holding all 4 hints
    public Image elementIcon;

    [Header("Element icons (optional)")]
    public Sprite noneIcon;
    public Sprite fireIcon;
    public Sprite frostIcon;
    public Sprite thunderIcon;

    [Header("References")]
    public ElementSystem playerElements;

    [Header("Hint Fade Settings")]
    public float hintFadeSpeed = 2f;
    public float hintLingerAfterFirstUse = 4f;

    Coroutine toastRoutine;
    string lastElement;

    // Per-hint state
    class HintState { public bool used; public float timer; public float alpha; }
    readonly HintState move     = new() { alpha = 1f };
    readonly HintState attack   = new() { alpha = 1f };
    readonly HintState element  = new() { alpha = 1f };
    readonly HintState interact = new() { alpha = 0f };

    void Awake()
    {
        Instance = this;
        if (toastLabel != null) toastLabel.text = "";
        if (objectiveLabel != null) objectiveLabel.text = "";
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        if (playerElements == null) playerElements = FindFirstObjectByType<ElementSystem>();
        SetObjective("Defeat the enemies ahead");
        ShowToast("Hold the flame. Walk the path.", 4f);
    }

    void Update()
    {
        // Element label
        if (playerElements != null)
        {
            string e = playerElements.currentSelectedElement;
            if (e != lastElement)
            {
                lastElement = e;
                if (elementLabel != null)
                    elementLabel.text = "Element: " + Pretty(e);
                if (elementIcon != null)
                {
                    Sprite s = IconFor(e);
                    elementIcon.sprite = s;
                    elementIcon.enabled = s != null;
                }
            }
        }

        // Hint fade
        UpdateHintFade(move);
        UpdateHintFade(attack);
        UpdateHintFade(element);
        UpdateHintFade(interact, lockVisible: true);
        RefreshHintsLabel();
    }

    // ---------- Hints ----------
    void RefreshHintsLabel()
    {
        if (hintsLabel == null) return;

        string s = "";
        s += HintLine("WASD  —  Move",            move.alpha);
        s += HintLine("LMB   —  Attack",          attack.alpha);
        s += HintLine("Q     —  Cycle Element",   element.alpha);
        if (interact.alpha > 0.01f)
            s += HintLine("F     —  Interact",     interact.alpha);

        hintsLabel.text = s.TrimEnd('\n');
    }

    string HintLine(string text, float alpha)
    {
        if (alpha < 0.01f) return "";
        byte a = (byte)Mathf.Clamp(alpha * 255f, 0f, 255f);
        return $"<alpha=#{a:X2}>{text}\n";
    }

    void UpdateHintFade(HintState h, bool lockVisible = false)
    {
        if (!h.used) { h.alpha = 1f; return; }
        if (lockVisible) return;

        if (h.timer > 0f) { h.timer -= Time.deltaTime; h.alpha = 1f; }
        else h.alpha = Mathf.MoveTowards(h.alpha, 0f, hintFadeSpeed * Time.deltaTime);
    }

    // ---------- Objective ----------
    public static void SetObjective(string text)
    {
        if (Instance == null || Instance.objectiveLabel == null) return;
        Instance.objectiveLabel.text = $"<color=#FFD580>{text}</color>";
    }

    // ---------- Toast ----------
    public static void ShowToast(string message, float duration = 4f)
    {
        if (Instance == null || Instance.toastLabel == null)
        {
            Debug.Log("[Zone1] " + message);
            return;
        }
        if (Instance.toastRoutine != null)
            Instance.StopCoroutine(Instance.toastRoutine);
        Instance.toastRoutine = Instance.StartCoroutine(Instance.Toast(message, duration));
    }

    IEnumerator Toast(string message, float duration)
    {
        toastLabel.text = $"<color=#FFE0B0>{message}</color>";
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

    // ---------- Hint triggers (call from player input) ----------
    public static void OnMoveUsed()      => Instance?.MarkUsed(Instance.move);
    public static void OnAttackUsed()    => Instance?.MarkUsed(Instance.attack);
    public static void OnElementCycled() => Instance?.MarkUsed(Instance.element);
    public static void OnInteractUsed()  { if (Instance) { Instance.interact.used = true; Instance.interact.alpha = 0f; } }

    public static void ShowInteractHint()
    {
        if (Instance == null) return;
        Instance.interact.alpha = 1f;
        Instance.interact.used = false;
    }

    public static void HideInteractHint()
    {
        if (Instance == null) return;
        Instance.interact.alpha = 0f;
        Instance.interact.used = true;   // ← add this to lock it at 0
    }

    void MarkUsed(HintState h)
    {
        if (!h.used) { h.used = true; h.timer = hintLingerAfterFirstUse; }
    }

    // ---------- Element helpers ----------
    Sprite IconFor(string e)
    {
        switch (e)
        {
            case GameplayTags.Element.fire:    return fireIcon;
            case GameplayTags.Element.frost:   return frostIcon;
            case GameplayTags.Element.thunder: return thunderIcon;
            default: return noneIcon;
        }
    }

    public static string Pretty(string e)
    {
        switch (e)
        {
            case GameplayTags.Element.fire:    return "<color=#FF7A30>FIRE</color>";
            case GameplayTags.Element.frost:   return "<color=#7FDBFF>FROST</color>";
            case GameplayTags.Element.thunder: return "<color=#FFE15A>THUNDER</color>";
            default: return "NONE";
        }
    }
}