using System.IO;
using UnityEngine;

public class PlayerDataManager : MonoBehaviour
{
    private const string PlayerSaveFileName = "player_save.json";

    private static string playerSavePath;

    [SerializeField] private PlayerData playerData = new PlayerData();
    [SerializeField] private PlayerCharacterController playerController;

    public PlayerData PlayerData => playerData;

    private void Awake()
    {
        InitializeSavePath();
        LoadPlayerData();
    }

    private void InitializeSavePath()
    {
        playerSavePath = Path.Combine(Application.persistentDataPath, PlayerSaveFileName);
    }

    public void SavePlayerData()
    {
        CapturePlayerState();

        string json = JsonUtility.ToJson(playerData, true);
        File.WriteAllText(playerSavePath, json);
        Debug.Log($"[PlayerDataManager] Player data saved to: {playerSavePath}");
    }

    public void LoadPlayerData()
    {
        if (!File.Exists(GetPlayerSavePath()))
        {
            return;
        }

        try
        {
            string json = File.ReadAllText(playerSavePath);
            PlayerData loadedData = JsonUtility.FromJson<PlayerData>(json);
            if (loadedData != null)
            {
                playerData = loadedData;
                Debug.Log("[PlayerDataManager] Player data loaded.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PlayerDataManager] Error loading player data: {e.Message}");
        }
    }

    public void ApplyPlayerData()
    {
        Rover.SetAllRadarUpgradeStates(playerData.IsRoverRadarUpgraded);

        PlayerCharacterController controller = GetPlayerController();
        if (controller == null)
        {
            Debug.LogWarning("[PlayerDataManager] Player controller not found. Cannot apply player data.");
            return;
        }

        controller.ApplySavedPlayerData(playerData);
    }

    public void SetMusicVolume(float volume)
    {
        playerData.MusicVolume = Mathf.Clamp01(volume);
    }

    public void SetSFXVolume(float volume)
    {
        playerData.SFXVolume = Mathf.Clamp01(volume);
    }

    public void SetRoverRadarUpgraded(bool upgraded)
    {
        playerData.IsRoverRadarUpgraded = upgraded;
        Rover.SetAllRadarUpgradeStates(upgraded);
    }

    public bool PlayerSaveExists()
    {
        return File.Exists(GetPlayerSavePath());
    }

    public void DeletePlayerSave()
    {
        if (File.Exists(GetPlayerSavePath()))
        {
            File.Delete(playerSavePath);
            Debug.Log("[PlayerDataManager] Player save file deleted.");
        }

        playerData = new PlayerData();
        Rover.SetAllRadarUpgradeStates(false);
    }

    public static string GetPlayerSavePath()
    {
        if (string.IsNullOrEmpty(playerSavePath))
        {
            playerSavePath = Path.Combine(Application.persistentDataPath, PlayerSaveFileName);
        }

        return playerSavePath;
    }

    private void CapturePlayerState()
    {
        if (Rover.TryGetAllRadarUpgradeState(out bool upgraded))
        {
            playerData.IsRoverRadarUpgraded = upgraded;
        }

        PlayerCharacterController controller = GetPlayerController();
        if (controller == null)
        {
            return;
        }

        playerData.SetTransform(controller.transform.position, controller.transform.rotation);

        Health health = controller.GetComponent<Health>();
        if (health != null)
        {
            playerData.Health = Mathf.Clamp(health.CurrentHealth, 0f, health.MaxHealth);
        }

        PlayerSurvival survival = controller.GetComponent<PlayerSurvival>();
        if (survival != null)
        {
            playerData.Hunger = Mathf.Clamp(survival.CurrentHunger, 0f, survival.MaximumHunger);
        }
    }

    private PlayerCharacterController GetPlayerController()
    {
        if (playerController != null)
        {
            return playerController;
        }

        playerController = FindFirstObjectByType<PlayerCharacterController>();
        return playerController;
    }
}
