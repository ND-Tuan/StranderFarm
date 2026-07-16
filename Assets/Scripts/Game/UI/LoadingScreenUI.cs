using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingScreenUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField, Min(0f)] private float fadeDuration = 0.2f;

    public static LoadingScreenUI CreateRuntimeLoadingScreen()
    {
        GameObject canvasObject = new GameObject("Runtime Loading Screen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panelObject = new GameObject("Loading Panel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        panelObject.transform.SetParent(canvasObject.transform, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image background = panelObject.GetComponent<Image>();
        background.color = new Color(0.03f, 0.04f, 0.05f, 1f);

        CanvasGroup group = panelObject.GetComponent<CanvasGroup>();

        GameObject titleObject = new GameObject("Title", typeof(RectTransform));
        titleObject.transform.SetParent(panelObject.transform, false);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, 60f);
        titleRect.sizeDelta = new Vector2(760f, 80f);

        TextMeshProUGUI titleText = titleObject.AddComponent<TextMeshProUGUI>();
        titleText.text = "Stranded Farm";
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.fontSize = 48f;
        titleText.color = Color.white;
        titleText.raycastTarget = false;

        GameObject statusObject = new GameObject("Status", typeof(RectTransform));
        statusObject.transform.SetParent(panelObject.transform, false);
        RectTransform statusRect = statusObject.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0.5f, 0.5f);
        statusRect.anchorMax = new Vector2(0.5f, 0.5f);
        statusRect.pivot = new Vector2(0.5f, 0.5f);
        statusRect.anchoredPosition = new Vector2(0f, -18f);
        statusRect.sizeDelta = new Vector2(760f, 42f);

        TextMeshProUGUI status = statusObject.AddComponent<TextMeshProUGUI>();
        status.text = "Loading...";
        status.alignment = TextAlignmentOptions.Center;
        status.fontSize = 24f;
        status.color = new Color(0.82f, 0.9f, 0.96f, 1f);
        status.raycastTarget = false;

        GameObject sliderObject = new GameObject("Progress", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(panelObject.transform, false);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = new Vector2(0f, -76f);
        sliderRect.sizeDelta = new Vector2(560f, 16f);

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        RectTransform fillArea = CreateRect("Fill Area", sliderObject.transform);
        fillArea.anchorMin = Vector2.zero;
        fillArea.anchorMax = Vector2.one;
        fillArea.offsetMin = Vector2.zero;
        fillArea.offsetMax = Vector2.zero;

        RectTransform fill = CreateImage("Fill", fillArea, new Color(0.27f, 0.78f, 0.62f, 1f));
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        RectTransform backgroundRect = CreateImage("Background", sliderObject.transform, new Color(1f, 1f, 1f, 0.18f));
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        backgroundRect.SetAsFirstSibling();

        slider.fillRect = fill;
        slider.targetGraphic = fill.GetComponent<Image>();

        LoadingScreenUI loadingScreen = panelObject.AddComponent<LoadingScreenUI>();
        loadingScreen.canvasGroup = group;
        loadingScreen.progressBar = slider;
        loadingScreen.statusText = status;
        loadingScreen.HideImmediate();
        return loadingScreen;
    }

    private void Awake()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }
    }

    public void Show(string message, float progress)
    {
        gameObject.SetActive(true);
        SetProgress(progress, message);

        canvasGroup.DOKill();
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    public void SetProgress(float progress, string message = null)
    {
        if (progressBar != null)
        {
            progressBar.value = Mathf.Clamp01(progress);
        }

        if (statusText != null && !string.IsNullOrEmpty(message))
        {
            statusText.text = message;
        }
    }

    public void Hide()
    {
        canvasGroup.DOKill();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.DOFade(0f, fadeDuration)
            .SetUpdate(true)
            .OnComplete(() => gameObject.SetActive(false));
    }

    private void HideImmediate()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        gameObject.SetActive(false);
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
        image.raycastTarget = false;
        return imageObject.GetComponent<RectTransform>();
    }
}
