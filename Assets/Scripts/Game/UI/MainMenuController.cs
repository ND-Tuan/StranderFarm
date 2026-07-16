using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string mainSceneName = "Main";
    [SerializeField] private string gameTitle = "Stranded Farm";
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private TMP_FontAsset fontAsset;

    private Button continueButton;
    private GameObject settingsPanel;
    private Slider volumeSlider;
    private Toggle fullscreenToggle;

    private void Awake()
    {
        EnsureEventSystem();
        BuildMenu();
    }

    private void OnEnable()
    {
        RefreshContinueButton();
    }

    private void BuildMenu()
    {
        Canvas canvas = CreateCanvas();
        GameObject background = CreatePanel("Background", canvas.transform, new Color(0.025f, 0.035f, 0.04f, 1f));
        Image backgroundImage = background.GetComponent<Image>();
        if (backgroundSprite != null)
        {
            backgroundImage.sprite = backgroundSprite;
            backgroundImage.color = Color.white;
        }

        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        Stretch(backgroundRect);

        RectTransform content = CreateRect("Content", background.transform);
        content.anchorMin = new Vector2(0.5f, 0.5f);
        content.anchorMax = new Vector2(0.5f, 0.5f);
        content.pivot = new Vector2(0.5f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(520f, 620f);

        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 18f;
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        TextMeshProUGUI title = CreateText("Title", content, gameTitle, 90f, Color.white, TextAlignmentOptions.Center);
        title.rectTransform.sizeDelta = new Vector2(1560f, 180f);
        LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
        titleLayout.preferredWidth = 1560f;
        titleLayout.preferredHeight = 180f;

        AddSpacer(content, 18f);

        continueButton = CreateMenuButton("Continue", content, ContinueGame);
        CreateMenuButton("New Game", content, NewGame);
        CreateMenuButton("Settings", content, OpenSettings);
        CreateMenuButton("Exit", content, ExitGame);

        BuildSettingsPanel(canvas.transform);
        RefreshContinueButton();
    }

    private Canvas CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Main Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    private void BuildSettingsPanel(Transform parent)
    {
        settingsPanel = CreatePanel("Settings Panel", parent, new Color(0.03f, 0.045f, 0.05f, 0.96f));
        RectTransform panelRect = settingsPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(560f, 420f);

        VerticalLayoutGroup layout = settingsPanel.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 18f;
        layout.padding = new RectOffset(44, 44, 34, 34);
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        TextMeshProUGUI title = CreateText("Settings Title", settingsPanel.transform, "Settings", 36f, Color.white, TextAlignmentOptions.Center);
        LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
        titleLayout.preferredWidth = 460f;
        titleLayout.preferredHeight = 60f;

        CreateText("Volume Label", settingsPanel.transform, "Master Volume", 22f, Color.white, TextAlignmentOptions.Left);
        volumeSlider = CreateSlider(settingsPanel.transform, AudioListener.volume);
        volumeSlider.onValueChanged.AddListener(value => AudioListener.volume = value);

        fullscreenToggle = CreateToggle(settingsPanel.transform, "Fullscreen", Screen.fullScreen);
        fullscreenToggle.onValueChanged.AddListener(value => Screen.fullScreen = value);

        AddSpacer(settingsPanel.transform, 12f);
        CreateMenuButton("Back", settingsPanel.transform, CloseSettings, 280f);

        settingsPanel.SetActive(false);
    }

    private Button CreateMenuButton(string label, Transform parent, UnityEngine.Events.UnityAction onClick, float width = 340f)
    {
        GameObject buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, 58f);

        LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
        layout.preferredWidth = width;
        layout.preferredHeight = 58f;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.16f, 0.38f, 0.35f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.16f, 0.38f, 0.35f, 1f);
        colors.highlightedColor = new Color(0.22f, 0.52f, 0.48f, 1f);
        colors.pressedColor = new Color(0.11f, 0.28f, 0.26f, 1f);
        colors.disabledColor = new Color(0.18f, 0.2f, 0.2f, 0.75f);
        button.colors = colors;

        TextMeshProUGUI text = CreateText("Label", buttonObject.transform, label, 24f, Color.white, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);

        return button;
    }

    private Slider CreateSlider(Transform parent, float value)
    {
        GameObject sliderObject = new GameObject("Volume Slider", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);

        RectTransform rect = sliderObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(420f, 24f);

        LayoutElement layout = sliderObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 420f;
        layout.preferredHeight = 24f;

        RectTransform background = CreateImage("Background", sliderObject.transform, new Color(1f, 1f, 1f, 0.18f));
        Stretch(background);

        RectTransform fillArea = CreateRect("Fill Area", sliderObject.transform);
        Stretch(fillArea);

        RectTransform fill = CreateImage("Fill", fillArea, new Color(0.27f, 0.78f, 0.62f, 1f));
        Stretch(fill);

        RectTransform handle = CreateImage("Handle", sliderObject.transform, Color.white);
        handle.sizeDelta = new Vector2(22f, 34f);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = Mathf.Clamp01(value);
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        return slider;
    }

    private Toggle CreateToggle(Transform parent, string label, bool value)
    {
        GameObject toggleObject = new GameObject(label, typeof(RectTransform), typeof(Toggle));
        toggleObject.transform.SetParent(parent, false);

        RectTransform rect = toggleObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(420f, 42f);

        LayoutElement layout = toggleObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 420f;
        layout.preferredHeight = 42f;

        RectTransform box = CreateImage("Box", toggleObject.transform, new Color(1f, 1f, 1f, 0.18f));
        box.anchorMin = new Vector2(0f, 0.5f);
        box.anchorMax = new Vector2(0f, 0.5f);
        box.pivot = new Vector2(0f, 0.5f);
        box.anchoredPosition = Vector2.zero;
        box.sizeDelta = new Vector2(34f, 34f);

        RectTransform check = CreateImage("Check", box, new Color(0.27f, 0.78f, 0.62f, 1f));
        check.anchorMin = new Vector2(0.5f, 0.5f);
        check.anchorMax = new Vector2(0.5f, 0.5f);
        check.pivot = new Vector2(0.5f, 0.5f);
        check.anchoredPosition = Vector2.zero;
        check.sizeDelta = new Vector2(22f, 22f);

        TextMeshProUGUI text = CreateText("Label", toggleObject.transform, label, 22f, Color.white, TextAlignmentOptions.Left);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(48f, 0f);
        textRect.offsetMax = Vector2.zero;

        Toggle toggle = toggleObject.GetComponent<Toggle>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.isOn = value;
        return toggle;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null)
        {
            tmp.font = fontAsset;
        }

        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        Image image = panel.GetComponent<Image>();
        image.color = color;
        return panel;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject rectObject = new GameObject(name, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return rectObject.GetComponent<RectTransform>();
    }

    private static RectTransform CreateImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        return imageObject.GetComponent<RectTransform>();
    }

    private void AddSpacer(Transform parent, float height)
    {
        RectTransform spacer = CreateRect("Spacer", parent);
        LayoutElement layout = spacer.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
    }

    private void ContinueGame()
    {
        if (!HasAnySave())
        {
            RefreshContinueButton();
            return;
        }

        SceneManager.LoadScene(mainSceneName);
    }

    private void NewGame()
    {
        DeleteSaveIfExists(SaveSystem.GetSavePath());
        DeleteSaveIfExists(WorldStateManager.GetWorldSavePath());
        DeleteSaveIfExists(PlayerDataManager.GetPlayerSavePath());
        SceneManager.LoadScene(mainSceneName);
    }

    private void OpenSettings()
    {
        volumeSlider.value = AudioListener.volume;
        fullscreenToggle.isOn = Screen.fullScreen;
        settingsPanel.SetActive(true);
    }

    private void CloseSettings()
    {
        settingsPanel.SetActive(false);
    }

    private void ExitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void RefreshContinueButton()
    {
        if (continueButton != null)
        {
            continueButton.interactable = HasAnySave();
        }
    }

    private bool HasAnySave()
    {
        return File.Exists(SaveSystem.GetSavePath())
            || File.Exists(WorldStateManager.GetWorldSavePath())
            || File.Exists(PlayerDataManager.GetPlayerSavePath());
    }

    private void DeleteSaveIfExists(string path)
    {
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
