using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light))]
public class DayNightCycle : MonoBehaviour
{
    [Header("Time")]
    [SerializeField, Min(1f)] private float dayDurationInSeconds = 600f;
    [SerializeField, Range(0f, 24f)] private float startingHour = 8f;
    [SerializeField, Min(1)] private int startingDay = 1;
    [SerializeField] private bool timeIsRunning = true;

    [Header("Celestial Lights")]
    [SerializeField] private Light sunLight;
    [SerializeField] private Light moonLight;
    [SerializeField, Min(0f)] private float sunMaxIntensity = 1.55f;
    [SerializeField, Min(0f)] private float moonMaxIntensity = 0.32f;
    [SerializeField, Range(-180f, 180f)] private float orbitYaw = -30f;

    [Header("Moon Visual")]
    [SerializeField] private Color moonLightColor = new Color(0.58f, 0.68f, 1f);
    [SerializeField] private Color moonDiscColor = new Color(0.78f, 0.86f, 1f);
    [SerializeField, Min(1f)] private float moonDiscExponent = 6000f;
    [SerializeField, Min(0f)] private float moonDiscMultiplier = 25f;
    [SerializeField] private Color moonHaloColor = new Color(0.3f, 0.45f, 0.8f);
    [SerializeField, Min(1f)] private float moonHaloExponent = 180f;
    [SerializeField, Range(0f, 1f)] private float moonHaloContribution = 0.18f;

    [Header("Environment")]
    [SerializeField] private bool updateEnvironment = true;
    [SerializeField] private Color dayAmbientColor = new Color(0.78f, 0.82f, 0.86f);
    [SerializeField] private Color nightAmbientColor = new Color(0.08f, 0.1f, 0.17f);
    [SerializeField] private Color dayFogColor = new Color(0.73f, 0.9f, 1f);
    [SerializeField] private Color nightFogColor = new Color(0.035f, 0.05f, 0.1f);
    [SerializeField] private Color daySkyTopColor = new Color(0.18f, 0.58f, 1f);
    [SerializeField] private Color daySkyBottomColor = new Color(0.72f, 0.94f, 1f);
    [SerializeField] private Color nightSkyTopColor = new Color(0.015f, 0.025f, 0.075f);
    [SerializeField] private Color nightSkyBottomColor = new Color(0.05f, 0.075f, 0.15f);
    [SerializeField] private Color nightHorizonColor = new Color(0.1f, 0.12f, 0.22f);
    [SerializeField, Min(0f)] private float daySkyboxExposure = 1.15f;
    [SerializeField, Min(0f)] private float nightSkyboxExposure = 0.35f;
    [SerializeField, Range(0f, 1f)] private float nightThreshold = 0.08f;

    [Header("Night Darkness")]
    [SerializeField] private bool useNightPostProcessing = true;
    [SerializeField, Range(-10f, 0f)] private float nightPostExposure = -0.8f;
    [SerializeField, Range(0f, 1f)] private float nightVignetteIntensity = 0.22f;
    [SerializeField, Range(0f, 1f)] private float nightReflectionIntensity = 0.3f;

    [Header("Events")]
    [SerializeField] private UnityEvent<int> onNewDay;
    [SerializeField] private UnityEvent<bool> onNightChanged;

    private float currentHour;
    private int currentDay;
    private bool isNight;
    private Material originalSkybox;
    private Material runtimeSkybox;
    private GameObject nightVolumeObject;
    private ColorAdjustments nightColorAdjustments;
    private Vignette nightVignette;
    private int lastDisplayedDay = -1;
    private int lastDisplayedMinute = -1;
    private bool lastDisplayedNight;

    public event Action<int> NewDay;
    public event Action<bool> NightChanged;

    public float CurrentHour => currentHour;
    public int CurrentDay => currentDay;
    public bool IsNight => isNight;
    public bool TimeIsRunning
    {
        get => timeIsRunning;
        set => timeIsRunning = value;
    }

    private void Awake()
    {
        if (sunLight == null)
        {
            sunLight = GetComponent<Light>();
        }

        currentHour = startingHour % 24f;
        currentDay = Mathf.Max(1, startingDay);
        CreateRuntimeSkybox();
        CreateNightVolume();
        ApplyLighting(true);
        UpdateTimeUI(true);
    }

    private void Update()
    {
        if (timeIsRunning)
        {
            AdvanceTime(Time.deltaTime * 24f / dayDurationInSeconds);
        }

        ApplyLighting(false);
    }

    public void AdvanceTime(float hours)
    {
        if (hours <= 0f)
        {
            return;
        }

        currentHour += hours;

        while (currentHour >= 24f)
        {
            currentHour -= 24f;
            currentDay++;
            NewDay?.Invoke(currentDay);
            onNewDay?.Invoke(currentDay);
        }

        UpdateTimeUI(false);
    }

    public void SetTime(float hour)
    {
        currentHour = Mathf.Repeat(hour, 24f);
        ApplyLighting(false);
        UpdateTimeUI(true);
    }

    public void SetTime(int day, float hour)
    {
        currentDay = Mathf.Max(1, day);
        SetTime(hour);
    }

    private void CreateRuntimeSkybox()
    {
        if (!updateEnvironment || RenderSettings.skybox == null)
        {
            return;
        }

        originalSkybox = RenderSettings.skybox;
        runtimeSkybox = new Material(originalSkybox)
        {
            name = $"{originalSkybox.name} (Day Night Runtime)"
        };
        RenderSettings.skybox = runtimeSkybox;
    }

    private void OnDestroy()
    {
        if (runtimeSkybox != null && RenderSettings.skybox == runtimeSkybox)
        {
            RenderSettings.skybox = originalSkybox;
        }

        if (runtimeSkybox != null)
        {
            Destroy(runtimeSkybox);
        }

        if (nightVolumeObject != null)
        {
            Destroy(nightVolumeObject);
        }
    }

    private void CreateNightVolume()
    {
        if (!useNightPostProcessing)
        {
            return;
        }

        nightVolumeObject = new GameObject("Day Night Runtime Volume");
        nightVolumeObject.transform.SetParent(transform);

        Volume volume = nightVolumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100f;
        volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();

        nightColorAdjustments = volume.profile.Add<ColorAdjustments>();
        nightColorAdjustments.postExposure.overrideState = true;

        nightVignette = volume.profile.Add<Vignette>();
        nightVignette.intensity.overrideState = true;
        nightVignette.smoothness.overrideState = true;
        nightVignette.smoothness.value = 0.65f;
    }

    private void ApplyLighting(bool forceNightEvent)
    {
        float normalizedTime = currentHour / 24f;
        float sunHeight = Mathf.Sin((normalizedTime - 0.25f) * Mathf.PI * 2f);
        float daylight = Mathf.Clamp01(sunHeight * 4f);

        if (sunLight != null)
        {
            sunLight.transform.rotation = Quaternion.Euler(normalizedTime * 360f - 90f, orbitYaw, 0f);
            sunLight.intensity = daylight * sunMaxIntensity;
        }

        if (moonLight != null)
        {
            moonLight.transform.rotation = Quaternion.Euler(normalizedTime * 360f + 90f, orbitYaw, 0f);
            moonLight.color = moonLightColor;
            moonLight.intensity = (1f - daylight) * moonMaxIntensity;
        }

        if (updateEnvironment)
        {
            Color ambientColor = Color.Lerp(nightAmbientColor, dayAmbientColor, daylight);
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.ambientSkyColor = ambientColor;
            RenderSettings.ambientEquatorColor = ambientColor * 0.75f;
            RenderSettings.ambientGroundColor = ambientColor * 0.5f;
            RenderSettings.fogColor = Color.Lerp(nightFogColor, dayFogColor, daylight);
            RenderSettings.reflectionIntensity = Mathf.Lerp(nightReflectionIntensity, 1f, daylight);

            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                RenderSettings.skybox.SetFloat(
                    "_Exposure",
                    Mathf.Lerp(nightSkyboxExposure, daySkyboxExposure, daylight));
            }

            UpdateSkyboxColors(daylight);
        }

        UpdateNightPostProcessing(daylight);

        bool nightNow = daylight <= nightThreshold;
        if (forceNightEvent || nightNow != isNight)
        {
            isNight = nightNow;
            NightChanged?.Invoke(isNight);
            onNightChanged?.Invoke(isNight);
        }

        UpdateTimeUI(false);
    }

    private void UpdateTimeUI(bool force)
    {
        if (UIController.Instance == null)
        {
            return;
        }

        int currentMinute = Mathf.FloorToInt(Mathf.Repeat(currentHour, 24f) * 60f);
        if (!force
            && currentDay == lastDisplayedDay
            && currentMinute == lastDisplayedMinute
            && isNight == lastDisplayedNight)
        {
            return;
        }

        lastDisplayedDay = currentDay;
        lastDisplayedMinute = currentMinute;
        lastDisplayedNight = isNight;
        UIController.Instance.UpdateWorldTime(currentDay, currentHour, isNight);
    }

    private void UpdateNightPostProcessing(float daylight)
    {
        if (nightColorAdjustments == null || nightVignette == null)
        {
            return;
        }

        nightColorAdjustments.postExposure.value = Mathf.Lerp(nightPostExposure, 0f, daylight);
        nightVignette.intensity.value = Mathf.Lerp(nightVignetteIntensity, 0f, daylight);
    }

    private void UpdateSkyboxColors(float daylight)
    {
        Material skybox = RenderSettings.skybox;
        if (skybox == null)
        {
            return;
        }

        SetSkyboxColor(skybox, "_SkyGradientTop", Color.Lerp(nightSkyTopColor, daySkyTopColor, daylight));
        SetSkyboxColor(skybox, "_SkyGradientBottom", Color.Lerp(nightSkyBottomColor, daySkyBottomColor, daylight));
        SetSkyboxColor(skybox, "_HorizonLineColor", Color.Lerp(nightHorizonColor, daySkyBottomColor, daylight));

        if (skybox.HasProperty("_SunDiscMultiplier"))
        {
            skybox.SetFloat("_SunDiscMultiplier", Mathf.Lerp(0f, 100f, daylight));
        }

        if (skybox.HasProperty("_SunHaloContribution"))
        {
            skybox.SetFloat("_SunHaloContribution", daylight * 0.5f);
        }

        if (moonLight != null && skybox.HasProperty("_MoonDirection"))
        {
            skybox.SetVector("_MoonDirection", -moonLight.transform.forward);
            skybox.SetColor("_MoonDiscColor", moonDiscColor);
            skybox.SetFloat("_MoonDiscExponent", moonDiscExponent);
            skybox.SetFloat("_MoonDiscMultiplier", moonDiscMultiplier);
            skybox.SetColor("_MoonHaloColor", moonHaloColor);
            skybox.SetFloat("_MoonHaloExponent", moonHaloExponent);
            skybox.SetFloat("_MoonHaloContribution", moonHaloContribution);
            skybox.SetFloat("_MoonVisibility", 1f - daylight);
        }
    }

    private static void SetSkyboxColor(Material skybox, string propertyName, Color color)
    {
        if (skybox.HasProperty(propertyName))
        {
            skybox.SetColor(propertyName, color);
        }
    }

    private void OnValidate()
    {
        dayDurationInSeconds = Mathf.Max(1f, dayDurationInSeconds);
        startingDay = Mathf.Max(1, startingDay);

        if (sunLight == null)
        {
            sunLight = GetComponent<Light>();
        }
    }
}
