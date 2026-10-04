using System;
using UnityEngine;

public static class SaveService
{
    public static SaveData Data { get; private set; } = new SaveData();

    public static bool IsLoaded { get; private set; }

    public static event Action<SaveData> OnLoaded;

    public static void LoadFromPlatform()
    {
        if (IsLoaded)
            return;

        string json = null;

        if (PlatformBootstrap.Platform != null)
        {
            json = PlatformBootstrap.Platform.LoadProgress(SaveKeys.RingLockSaveV1);
        }

        // Локальный fallback/кэш.
        if (string.IsNullOrEmpty(json))
        {
            json = PlayerPrefs.GetString(SaveKeys.RingLockSaveV1, string.Empty);
        }

        if (string.IsNullOrEmpty(json))
        {
            Data = new SaveData();
        }
        else
        {
            try
            {
                Data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("SaveService: save corrupted: " + e.Message);
                Data = new SaveData();
            }
        }

        NormalizeSave();
        
        IsLoaded = true;
        OnLoaded?.Invoke(Data);
    }

    public static void Save()
    {
        if (!IsLoaded)
        {
            Debug.LogWarning("SaveService: save requested before load completed. Skipping.");
            return;
        }

        NormalizeSave();

        Data.updatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        string json = JsonUtility.ToJson(Data);

        PlayerPrefs.SetString(SaveKeys.RingLockSaveV1, json);
        PlayerPrefs.Save();

        if (PlatformBootstrap.Platform != null)
        {
            PlatformBootstrap.Platform.SaveProgress(SaveKeys.RingLockSaveV1, json);
        }
    }

    private static void NormalizeSave()
    {
        if (Data == null)
        {
            Data = new SaveData();
        }

        Data.version = Mathf.Max(1, Data.version);
        Data.coins = Mathf.Max(0, Data.coins);

        Data.currentLevel = Mathf.Max(1, Data.currentLevel);

        if (Data.selectedLevel < 1)
        {
            Data.selectedLevel = Data.currentLevel;
        }

        Data.selectedLevel = Mathf.Clamp(Data.selectedLevel, 1, Data.currentLevel);

        Data.bestScore = Mathf.Max(0, Data.bestScore);
        Data.cooldownUpgradeLevel = Mathf.Clamp(Data.cooldownUpgradeLevel, 0, 2);
    }
}