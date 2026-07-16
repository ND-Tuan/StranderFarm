using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAssistant : MonoBehaviour
{
    private enum HintType
    {
        CriticalHunger,
        LowFood,
        PlantMoreCrops,
        PowerDeficit,
        LowStoredPower
    }

    [Serializable]
    private class AssistantHint
    {
        public HintType type;
        [TextArea(2, 4)] public string message;
        public AudioClip voiceClip = null;
        [Min(5f)] public float cooldown = 60f;
        [Min(1f)] public float popupDuration = 4f;
    }

    private readonly struct HintCandidate
    {
        public HintCandidate(HintType type, int priority)
        {
            Type = type;
            Priority = priority;
        }

        public HintType Type { get; }
        public int Priority { get; }
    }

    [Header("Timing")]
    [SerializeField, Min(0f)] private float startupDelay = 12f;
    [SerializeField, Min(1f)] private float checkInterval = 4f;
    [SerializeField, Min(5f)] private float globalCooldown = 24f;
    [SerializeField, Min(1)] private int maxHintsPerMinute = 2;

    [Header("Survival Rules")]
    [SerializeField, Range(0.01f, 1f)] private float criticalHungerRatio = 0.15f;
    [SerializeField, Range(0.01f, 1f)] private float lowHungerRatio = 0.35f;
    [SerializeField, Min(0)] private int lowFoodThreshold = 2;
    [SerializeField, Min(0)] private int minimumPlantedCrops = 3;

    [Header("Power Rules")]
    [SerializeField, Min(0f)] private float powerDeficitTolerance = 0.1f;
    [SerializeField, Min(0f)] private float lowStoredPowerThreshold = 12f;

    [Header("Audio")]
    [SerializeField] private AudioSource voiceSource;
    [SerializeField, Range(0f, 1f)] private float voiceVolume = 0.85f;
    [SerializeField] private bool interruptCurrentVoiceLine;

    [Header("Messages")]
    [SerializeField] private List<AssistantHint> hints = new()
    {
        new AssistantHint
        {
            type = HintType.CriticalHunger,
            message = "Bạn sắp kiệt sức vì đói. Hãy ăn ngay nếu có lương thực trong túi.",
            cooldown = 45f,
            popupDuration = 4f
        },
        new AssistantHint
        {
            type = HintType.LowFood,
            message = "Lương thực đang ít. Hãy thu hoạch hoặc chuẩn bị trồng thêm cây.",
            cooldown = 75f,
            popupDuration = 4f
        },
        new AssistantHint
        {
            type = HintType.PlantMoreCrops,
            message = "Bạn đang thiếu nguồn thức ăn ổn định. Trồng thêm cây sẽ giúp sống sót lâu hơn.",
            cooldown = 100f,
            popupDuration = 4.5f
        },
        new AssistantHint
        {
            type = HintType.PowerDeficit,
            message = "Sản lượng điện không đủ cho các công trình hiện tại. Hãy nạp nhiên liệu hoặc xây thêm nguồn phát.",
            cooldown = 75f,
            popupDuration = 4.5f
        },
        new AssistantHint
        {
            type = HintType.LowStoredPower,
            message = "Điện dự trữ sắp cạn. Tạm giảm tiêu thụ hoặc tăng sản lượng trước khi hệ thống dừng.",
            cooldown = 60f,
            popupDuration = 4.5f
        }
    };

    private readonly Dictionary<HintType, float> lastHintTimes = new();
    private readonly List<float> recentHintTimes = new();

    private PlayerSurvival survival;
    private float nextCheckTime;
    private float lastGlobalHintTime = float.NegativeInfinity;

    private void Awake()
    {
        EnsureVoiceSource();
    }

    private void Start()
    {
        survival = FindFirstObjectByType<PlayerSurvival>();
        nextCheckTime = Time.unscaledTime + startupDelay;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheckTime)
        {
            return;
        }

        nextCheckTime = Time.unscaledTime + checkInterval;
        TryShowBestHint();
    }

    private void TryShowBestHint()
    {
        if (!CanSpeakNow())
        {
            return;
        }

        if (survival == null)
        {
            survival = FindFirstObjectByType<PlayerSurvival>();
        }

        HintCandidate? bestCandidate = FindBestCandidate();
        if (!bestCandidate.HasValue)
        {
            return;
        }

        AssistantHint hint = GetHint(bestCandidate.Value.Type);
        if (hint == null || string.IsNullOrWhiteSpace(hint.message))
        {
            return;
        }

        Speak(hint);
    }

    private bool CanSpeakNow()
    {
        if (Time.unscaledTime - lastGlobalHintTime < globalCooldown)
        {
            return false;
        }

        if (UIController.Instance != null && UIController.Instance.IsBlockingScreenOpen())
        {
            return false;
        }

        TrimRecentHintTimes();
        return recentHintTimes.Count < maxHintsPerMinute;
    }

    private HintCandidate? FindBestCandidate()
    {
        HintCandidate? best = null;

        float hungerRatio = survival != null ? survival.HungerRatio : 1f;
        int foodCount = CountFoodItems();
        int plantedCrops = CountPlantedCrops();

        TryAddCandidate(HintType.CriticalHunger, hungerRatio <= criticalHungerRatio, 100, ref best);
        TryAddCandidate(
            HintType.LowStoredPower,
            IsPowerDeficit() && GameManager.Instance.CurrentPower <= lowStoredPowerThreshold,
            90,
            ref best
        );
        TryAddCandidate(HintType.PowerDeficit, IsPowerDeficit(), 75, ref best);
        TryAddCandidate(
            HintType.PlantMoreCrops,
            hungerRatio <= lowHungerRatio && foodCount <= lowFoodThreshold && plantedCrops < minimumPlantedCrops,
            60,
            ref best
        );
        TryAddCandidate(
            HintType.LowFood,
            hungerRatio <= lowHungerRatio && foodCount <= lowFoodThreshold,
            50,
            ref best
        );

        return best;
    }

    private void TryAddCandidate(HintType type, bool condition, int priority, ref HintCandidate? best)
    {
        if (!condition || IsHintOnCooldown(type))
        {
            return;
        }

        if (!best.HasValue || priority > best.Value.Priority)
        {
            best = new HintCandidate(type, priority);
        }
    }

    private bool IsHintOnCooldown(HintType type)
    {
        AssistantHint hint = GetHint(type);
        if (hint == null)
        {
            return true;
        }

        return lastHintTimes.TryGetValue(type, out float lastTime)
            && Time.unscaledTime - lastTime < hint.cooldown;
    }

    private void Speak(AssistantHint hint)
    {
        UIController.Instance?.ShowAssistantMessage(hint.message, hint.popupDuration);

        if (voiceSource != null && hint.voiceClip != null)
        {
            if (!voiceSource.isPlaying || interruptCurrentVoiceLine)
            {
                voiceSource.Stop();
                voiceSource.clip = hint.voiceClip;
                voiceSource.volume = voiceVolume;
                voiceSource.Play();
            }
        }

        lastHintTimes[hint.type] = Time.unscaledTime;
        lastGlobalHintTime = Time.unscaledTime;
        recentHintTimes.Add(Time.unscaledTime);
    }

    private int CountFoodItems()
    {
        if (InventoryController.Instance == null)
        {
            return 0;
        }

        int count = 0;
        foreach (InventoryCell cell in InventoryController.Instance.inventoryCells)
        {
            if (cell != null && cell.Item is FoodItem && cell.ItemsCount > 0)
            {
                count += cell.ItemsCount;
            }
        }

        return count;
    }

    private int CountPlantedCrops()
    {
        int count = 0;
        Soild[] soils = FindObjectsByType<Soild>(FindObjectsSortMode.None);
        foreach (Soild soil in soils)
        {
            if (soil != null && soil.HasPlantedCrop)
            {
                count++;
            }
        }

        return count;
    }

    private bool IsPowerDeficit()
    {
        return GameManager.Instance != null
            && GameManager.Instance.PowerConsumptionRate > GameManager.Instance.PowerGenerationRate + powerDeficitTolerance;
    }

    private AssistantHint GetHint(HintType type)
    {
        foreach (AssistantHint hint in hints)
        {
            if (hint != null && hint.type == type)
            {
                return hint;
            }
        }

        return null;
    }

    private void TrimRecentHintTimes()
    {
        float cutoff = Time.unscaledTime - 60f;
        for (int i = recentHintTimes.Count - 1; i >= 0; i--)
        {
            if (recentHintTimes[i] < cutoff)
            {
                recentHintTimes.RemoveAt(i);
            }
        }
    }

    private void EnsureVoiceSource()
    {
        if (voiceSource != null)
        {
            return;
        }

        voiceSource = GetComponent<AudioSource>();
        if (voiceSource == null)
        {
            voiceSource = gameObject.AddComponent<AudioSource>();
        }

        voiceSource.playOnAwake = false;
        voiceSource.loop = false;
        voiceSource.spatialBlend = 0f;
        voiceSource.volume = voiceVolume;
    }
}
