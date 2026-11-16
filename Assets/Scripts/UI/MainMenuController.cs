using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Volume Sub-Menu UI")]
    public GameObject volumePanel;
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public TMP_Text masterValueText;
    public TMP_Text musicValueText;
    public TMP_Text sfxValueText;

    private void Start()
    {
        GameAudioManager.EnsureVolumesLoaded();

        if (volumePanel == null)
        {
            BuildFallbackVolumeUI();
        }

        WireSlider(masterSlider, OnMasterVolumeChanged);
        WireSlider(musicSlider, OnMusicVolumeChanged);
        WireSlider(sfxSlider, OnSfxVolumeChanged);

        SyncSlidersFromAudio();

        if (volumePanel != null)
        {
            volumePanel.SetActive(false);
        }
    }

    // Call this when the Start button is clicked
    public void StartGame()
    {
        // Loads the next scene in the Build Settings (Level 1)
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    // Call this when the Quit button is clicked
    public void QuitGame()
    {
        Debug.Log("Quitting Game...");
        Application.Quit();
    }

    public void OpenVolumeMenu()
    {
        SyncSlidersFromAudio();
        if (volumePanel != null)
        {
            volumePanel.SetActive(true);
        }
    }

    public void CloseVolumeMenu()
    {
        if (volumePanel != null)
        {
            volumePanel.SetActive(false);
        }
        PlayerPrefs.Save();
    }

    public void OnMasterVolumeChanged(float val)
    {
        GameAudioManager.SetMasterVolume(val);
        UpdatePercentText(masterValueText, val);
    }

    public void OnMusicVolumeChanged(float val)
    {
        GameAudioManager.SetMusicVolume(val);
        UpdatePercentText(musicValueText, val);
    }

    public void OnSfxVolumeChanged(float val)
    {
        GameAudioManager.SetSfxVolume(val);
        UpdatePercentText(sfxValueText, val);
    }

    private void WireSlider(Slider slider, UnityAction<float> callback)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.RemoveListener(callback);
        slider.onValueChanged.AddListener(callback);
    }

    private void SyncSlidersFromAudio()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(GameAudioManager.MasterVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameAudioManager.MusicVolumeMultiplier);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameAudioManager.SfxVolumeMultiplier);

        UpdatePercentText(masterValueText, GameAudioManager.MasterVolume);
        UpdatePercentText(musicValueText, GameAudioManager.MusicVolumeMultiplier);
        UpdatePercentText(sfxValueText, GameAudioManager.SfxVolumeMultiplier);
    }

    private static void UpdatePercentText(TMP_Text label, float value)
    {
        if (label != null)
        {
            label.text = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
        }
    }

    private void BuildFallbackVolumeUI()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform canvasTransform = canvas.transform;
        Transform startTf = canvasTransform.Find("StartButton");
        Transform quitTf = canvasTransform.Find("QuitButton");
        TMP_FontAsset font = startTf != null ? startTf.GetComponentInChildren<TMP_Text>()?.font : null;

        if (startTf is RectTransform startRt)
        {
            startRt.anchoredPosition = new Vector2(startRt.anchoredPosition.x, -200f);
        }
        if (quitTf is RectTransform quitRt)
        {
            quitRt.anchoredPosition = new Vector2(quitRt.anchoredPosition.x, -400f);
        }

        if (startTf != null && canvasTransform.Find("VolumeButton") == null)
        {
            GameObject volBtnObj = Instantiate(startTf.gameObject, canvasTransform);
            volBtnObj.name = "VolumeButton";
            if (volBtnObj.transform is RectTransform volRt)
            {
                volRt.anchoredPosition = new Vector2(0f, -300f);
            }

            Button volBtn = volBtnObj.GetComponent<Button>();
            if (volBtn != null)
            {
                volBtn.onClick = new Button.ButtonClickedEvent();
                volBtn.onClick.AddListener(OpenVolumeMenu);
            }

            TMP_Text volLabel = volBtnObj.GetComponentInChildren<TMP_Text>();
            if (volLabel != null) volLabel.text = "Volume";
        }

        volumePanel = CreateRectObject("VolumePanel", canvasTransform, new Vector2(700f, 520f), Vector2.zero);
        Image panelImg = volumePanel.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.09f, 0.13f, 0.95f);

        CreateLabel("VolumeTitle", volumePanel.transform, "Volume Settings", 40f, font,
            new Vector2(0f, 195f), new Vector2(560f, 60f), TextAlignmentOptions.Center);

        CreateVolumeRow("Master", "Master Volume", volumePanel.transform, 90f, font,
            out masterSlider, out masterValueText);
        CreateVolumeRow("Music", "Music Volume", volumePanel.transform, -5f, font,
            out musicSlider, out musicValueText);
        CreateVolumeRow("Sfx", "SFX Volume", volumePanel.transform, -100f, font,
            out sfxSlider, out sfxValueText);

        GameObject backBtnObj = CreateRectObject("BackButton", volumePanel.transform, new Vector2(240f, 64f), new Vector2(0f, -195f));
        Image backImg = backBtnObj.AddComponent<Image>();
        backImg.color = Color.white;
        Button backBtn = backBtnObj.AddComponent<Button>();
        backBtn.targetGraphic = backImg;
        backBtn.onClick.AddListener(CloseVolumeMenu);

        TMP_Text backText = CreateLabel("Text (TMP)", backBtnObj.transform, "Back", 32f, font,
            Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
        backText.color = new Color(0.196f, 0.196f, 0.196f, 1f);
        RectTransform backTextRt = backText.rectTransform;
        backTextRt.anchorMin = Vector2.zero;
        backTextRt.anchorMax = Vector2.one;
        backTextRt.sizeDelta = Vector2.zero;
    }

    private void CreateVolumeRow(string prefix, string title, Transform parent, float yPos, TMP_FontAsset font,
        out Slider slider, out TMP_Text valueText)
    {
        CreateLabel(prefix + "Label", parent, title, 28f, font,
            new Vector2(-190f, yPos), new Vector2(220f, 45f), TextAlignmentOptions.Left);

        valueText = CreateLabel(prefix + "ValueText", parent, "100%", 28f, font,
            new Vector2(265f, yPos), new Vector2(90f, 45f), TextAlignmentOptions.Right);

        GameObject sliderObj = CreateRectObject(prefix + "Slider", parent, new Vector2(290f, 28f), new Vector2(55f, yPos));
        slider = sliderObj.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;

        GameObject bg = CreateStretchObject("Background", sliderObj.transform);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.25f, 0.27f, 0.34f, 1f);
        bgImg.raycastTarget = false;

        GameObject fillArea = CreateStretchObject("Fill Area", sliderObj.transform);
        GameObject fill = CreateStretchObject("Fill", fillArea.transform);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.28f, 0.72f, 0.96f, 1f);
        fillImg.raycastTarget = false;
        slider.fillRect = fill.GetComponent<RectTransform>();

        GameObject handleArea = CreateStretchObject("Handle Slide Area", sliderObj.transform);
        GameObject handle = CreateRectObject("Handle", handleArea.transform, new Vector2(22f, 34f), Vector2.zero);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.color = Color.white;
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = handleImg;
    }

    private static GameObject CreateRectObject(string name, Transform parent, Vector2 size, Vector2 anchoredPos)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
        return go;
    }

    private static GameObject CreateStretchObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    private static TMP_Text CreateLabel(string name, Transform parent, string text, float fontSize, TMP_FontAsset font,
        Vector2 anchoredPos, Vector2 size, TextAlignmentOptions alignment)
    {
        GameObject go = CreateRectObject(name, parent, size, anchoredPos);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }
}
