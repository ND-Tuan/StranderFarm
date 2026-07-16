using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private TMP_FontAsset fontAsset;

    private GameObject root;
    private GameObject pausePanel;
    private GameObject settingsPanel;
    private Slider volumeSlider;
    private Toggle fullscreenToggle;

    public bool IsOpen => root != null && root.activeSelf;

    private void Awake()
    {
        BuildMenu();
    }

    public void Open()
    {
        if (root == null)
        {
            BuildMenu();
        }

        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
        root.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (root != null)
        {
            root.SetActive(false);
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void HandleEscape()
    {
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            CloseSettings();
        }
        else
        {
            ResumeGame();
        }
    }

    private void OpenSettings()
    {
        volumeSlider.value = AudioListener.volume;
        fullscreenToggle.isOn = Screen.fullScreen;
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private void CloseSettings()
    {
        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    private void ReturnToMainMenu()
    {
        SaveLoadManager saveLoadManager = FindFirstObjectByType<SaveLoadManager>();
        if (saveLoadManager != null)
        {
            saveLoadManager.SaveBeforeSceneUnload();
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void BuildMenu()
    {
        if (root != null)
        {
            return;
        }

        root = new GameObject("Pause Menu", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject backdrop = CreatePanel("Backdrop", root.transform, new Color(0f, 0f, 0f, 0.72f));
        Stretch(backdrop.GetComponent<RectTransform>());

        pausePanel = CreateMenuPanel("Pause Panel", backdrop.transform, new Vector2(620f, 580f));
        AddTitle(pausePanel.transform, "TẠM DỪNG");
        AddSpacer(pausePanel.transform, 18f);
        CreateButton("TIẾP TỤC", pausePanel.transform, ResumeGame);
        CreateButton("CÀI ĐẶT", pausePanel.transform, OpenSettings);
        CreateButton("VỀ MAIN MENU", pausePanel.transform, ReturnToMainMenu);

        settingsPanel = CreateMenuPanel("Settings Panel", backdrop.transform, new Vector2(620f, 540f));
        AddTitle(settingsPanel.transform, "CÀI ĐẶT");
        CreateText("Âm lượng", settingsPanel.transform, 22f, TextAlignmentOptions.Left);
        volumeSlider = CreateSlider(settingsPanel.transform, AudioListener.volume);
        volumeSlider.onValueChanged.AddListener(value => AudioListener.volume = value);
        fullscreenToggle = CreateToggle(settingsPanel.transform, "Toàn màn hình", Screen.fullScreen);
        fullscreenToggle.onValueChanged.AddListener(value => Screen.fullScreen = value);
        AddSpacer(settingsPanel.transform, 12f);
        CreateButton("QUAY LẠI", settingsPanel.transform, CloseSettings, 280f);

        settingsPanel.SetActive(false);
        root.SetActive(false);
    }

    private GameObject CreateMenuPanel(string name, Transform parent, Vector2 size)
    {
        GameObject panel = CreatePanel(name, parent, new Color(0.035f, 0.065f, 0.06f, 0.98f));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 20f;
        layout.padding = new RectOffset(48, 48, 42, 42);
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return panel;
    }

    private void AddTitle(Transform parent, string label)
    {
        TextMeshProUGUI title = CreateText(label, parent, 50f, TextAlignmentOptions.Center);
        title.rectTransform.sizeDelta = new Vector2(520f, 90f);
        LayoutElement layout = title.gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 520f;
        layout.preferredHeight = 90f;
    }

    private Button CreateButton(string label, Transform parent, UnityEngine.Events.UnityAction callback,
        float width = 420f)
    {
        GameObject buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(width, 70f);

        LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
        layout.preferredWidth = width;
        layout.preferredHeight = 70f;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.16f, 0.38f, 0.35f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(callback);
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.16f, 0.38f, 0.35f, 1f);
        colors.highlightedColor = new Color(0.22f, 0.52f, 0.48f, 1f);
        colors.pressedColor = new Color(0.11f, 0.28f, 0.26f, 1f);
        button.colors = colors;

        TextMeshProUGUI text = CreateText(label, buttonObject.transform, 24f, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        return button;
    }

    private Slider CreateSlider(Transform parent, float value)
    {
        GameObject sliderObject = new GameObject("Volume Slider", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        SetLayoutSize(sliderObject, 420f, 26f);

        RectTransform background = CreateImage("Background", sliderObject.transform, new Color(1f, 1f, 1f, 0.18f));
        Stretch(background);
        RectTransform fillArea = CreateRect("Fill Area", sliderObject.transform);
        Stretch(fillArea);
        RectTransform fill = CreateImage("Fill", fillArea, new Color(0.27f, 0.78f, 0.62f, 1f));
        Stretch(fill);
        RectTransform handle = CreateImage("Handle", sliderObject.transform, Color.white);
        handle.sizeDelta = new Vector2(22f, 36f);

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
        SetLayoutSize(toggleObject, 420f, 44f);

        RectTransform box = CreateImage("Box", toggleObject.transform, new Color(1f, 1f, 1f, 0.18f));
        box.anchorMin = box.anchorMax = new Vector2(0f, 0.5f);
        box.pivot = new Vector2(0f, 0.5f);
        box.sizeDelta = new Vector2(36f, 36f);
        RectTransform check = CreateImage("Check", box, new Color(0.27f, 0.78f, 0.62f, 1f));
        check.anchorMin = check.anchorMax = check.pivot = new Vector2(0.5f, 0.5f);
        check.sizeDelta = new Vector2(24f, 24f);

        TextMeshProUGUI text = CreateText(label, toggleObject.transform, 22f, TextAlignmentOptions.Left);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(52f, 0f);

        Toggle toggle = toggleObject.GetComponent<Toggle>();
        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.isOn = value;
        return toggle;
    }

    private TextMeshProUGUI CreateText(string text, Transform parent, float size, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject("Label", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        textObject.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 40f);
        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null)
        {
            tmp.font = fontAsset;
        }

        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = Color.white;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject.GetComponent<RectTransform>();
    }

    private static RectTransform CreateImage(string name, Transform parent, Color color)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        gameObject.GetComponent<Image>().color = color;
        return gameObject.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetLayoutSize(GameObject gameObject, float width, float height)
    {
        gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
        LayoutElement layout = gameObject.AddComponent<LayoutElement>();
        layout.preferredWidth = width;
        layout.preferredHeight = height;
    }

    private static void AddSpacer(Transform parent, float height)
    {
        RectTransform spacer = CreateRect("Spacer", parent);
        spacer.sizeDelta = new Vector2(0f, height);
        LayoutElement layout = spacer.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
    }
}
