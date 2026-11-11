using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerElementManager : MonoBehaviour
{
    public static PlayerElementManager Instance;

    public TMP_Text elementLabel;
    public TMP_Text toastLabel;
    public Image elementIcon;

    [Header("Element icons (optional)")]
    public Sprite noneIcon;
    public Sprite fireIcon;
    public Sprite frostIcon;
    public Sprite thunderIcon;

    [Header("Element Effects On Weapons")]
    public GameObject[] meleeWeaponEffects;
    public GameObject[] rangedWeaponEffects;

    [Space]
    public ElementSystem playerElements;

    Coroutine toastRoutine;
    internal string lastElement;

    private void Awake()
    {
        Instance = this;
        if (toastLabel != null) toastLabel.text = "";
    }


    // Start is called once before the first execution of Update after the MonoBehaviour is created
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
        SetWeaponEffect();
    }

    public void SetWeaponEffect()
    {
        foreach (GameObject item in meleeWeaponEffects)
        {
            item.SetActive(false);
        }
        foreach (GameObject item in rangedWeaponEffects)
        {
            item.SetActive(false);
        }

        if (playerElements.currentSelectedElement.Contains("fire"))
        {
            meleeWeaponEffects[0].SetActive(true);
            rangedWeaponEffects[0].SetActive(true);
        }
        else if (playerElements.currentSelectedElement.Contains("frost"))
        {
            meleeWeaponEffects[1].SetActive(true);
            rangedWeaponEffects[1].SetActive(true);
        }
        else if (playerElements.currentSelectedElement.Contains("thunder"))
        {
            meleeWeaponEffects[2].SetActive(true);
            rangedWeaponEffects[2].SetActive(true);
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
