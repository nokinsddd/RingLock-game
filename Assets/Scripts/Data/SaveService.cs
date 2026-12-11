using System;
using UnityEngine;

public static class SaveService
{
    private const int CurrentSaveVersion = 1;

    public static SaveData Data { get; private set; } = new SaveData();

    public static bool IsLoaded { get; private set; }

    /// <summary>
    /// True when the last load ended with an error (corrupted data or cloud read failure).
    /// In this state the game remains playable, but writing is blocked to avoid overwriting
    /// a potentially recoverable cloud save.
    /// </summary>
    public static bool LoadFailed { get; private set; }

    public static event Action<int> OnCoinsRecordBroken;
    public static event Action<SaveData> OnLoaded;

    public static bool LoadFromPlatform()
    {
        if (IsLoaded)
            return true;

        IPlatformService platform = PlatformBootstrap.Platform;

        if (platform == null)
        {
#if UNITY_EDITOR
            return LoadLocalEditor();
#else
            Debug.LogWarning("SaveService: platform is not available, save cannot be loaded.");
            return false;
#endif
        }

        SaveLoadResult result;

        try
        {
            result = platform.LoadProgress(SaveKeys.RingLockSaveV1);
        }
        catch (Exception e)
        {
            LoadFailed = true;
            Debug.LogWarning("SaveService: platform load threw: " + e.Message);
            return false;
        }

        switch (result.Status)
        {
            case SaveLoadStatus.Success:
                return ApplyLoadedJson(result.Json, true);

            case SaveLoadStatus.Empty:
                Data = new SaveData();
                LoadFailed = false;
                IsLoaded = true;
                NormalizeSave();
                OnLoaded?.Invoke(Data);
                return true;

            case SaveLoadStatus.Error:
                LoadFailed = true;
                Debug.LogWarning("SaveService: save load error: " + result.ErrorMessage);
                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// Creates an in-memory save when loading failed. The game stays playable, but Save()
    /// remains blocked until a successful load is available.
    /// </summary>
    public static bool CreateFallbackSave()
    {
        if (IsLoaded)
            return true;

        Data = new SaveData();
        LoadFailed = true;
        IsLoaded = true;
        NormalizeSave();
        OnLoaded?.Invoke(Data);
        Debug.LogWarning("SaveService: using in-memory fallback save; writing is blocked.");
        return true;
    }

    public static void Save()
    {
        Save(null);
    }

    public static void Save(Action<bool> completed)
    {
        if (!IsLoaded)
        {
            Debug.LogWarning("SaveService: save requested before load completed. Skipping.");
            completed?.Invoke(false);
            return;
        }

        if (LoadFailed)
        {
            Debug.LogWarning("SaveService: save blocked because the previous load failed.");
            completed?.Invoke(false);
            return;
        }

        NormalizeSave();

        Data.updatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (Data.coins > Data.bestCoinsEver)
        {
            Data.bestCoinsEver = Data.coins;
            OnCoinsRecordBroken?.Invoke((int)Data.bestCoinsEver);
        }

        string json = JsonUtility.ToJson(Data);
        IPlatformService platform = PlatformBootstrap.Platform;

        if (platform == null)
        {
#if UNITY_EDITOR
            PlayerPrefs.SetString(SaveKeys.RingLockSaveV1, json);
            PlayerPrefs.Save();
            completed?.Invoke(true);
#else
            Debug.LogWarning("SaveService: platform is not available, save skipped.");
            completed?.Invoke(false);
#endif
            return;
        }

        try
        {
            platform.SaveProgress(SaveKeys.RingLockSaveV1, json, success =>
            {
                if (!success)
                    Debug.LogWarning("SaveService: platform did not confirm the save.");

                completed?.Invoke(success);
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("SaveService: platform save threw: " + e.Message);
            completed?.Invoke(false);
        }
    }

    public static int GetStars(int level)
    {
        if (!IsLoaded || Data == null)
            return 0;

        if (level < 0 || level >= Data.levelStars.Count)
            return 0;

        return Mathf.Clamp(Data.levelStars[level], 0, 3);
    }

    public static void SetStars(int level, int stars)
    {
        if (!IsLoaded || Data == null)
            return;

        EnsureStarsCapacity(level);

        stars = Mathf.Clamp(stars, 0, 3);

        if (stars > Data.levelStars[level])
        {
            Data.levelStars[level] = stars;
        }
    }

    public static bool IsPassed(int level)
    {
        return GetStars(level) > 0;
    }

    private static bool ApplyLoadedJson(string json, bool fromPlatform)
    {
        if (string.IsNullOrEmpty(json))
        {
            Data = new SaveData();
            LoadFailed = false;
            IsLoaded = true;
            NormalizeSave();
            OnLoaded?.Invoke(Data);
            return true;
        }

        try
        {
            SaveData loaded = JsonUtility.FromJson<SaveData>(json);

            if (loaded == null)
                throw new InvalidOperationException("empty save object");

            Data = loaded;
            LoadFailed = false;
            MigrateSave();
            NormalizeSave();
            IsLoaded = true;
            OnLoaded?.Invoke(Data);

            Debug.Log("SaveService: save loaded from " + (fromPlatform ? "platform" : "local storage") + ".");
            return true;
        }
        catch (Exception e)
        {
            LoadFailed = true;
            Debug.LogWarning("SaveService: save corrupted: " + e.Message);
            return false;
        }
    }

#if UNITY_EDITOR
    private static bool LoadLocalEditor()
    {
        if (!PlayerPrefs.HasKey(SaveKeys.RingLockSaveV1))
        {
            Data = new SaveData();
            LoadFailed = false;
            IsLoaded = true;
            NormalizeSave();
            OnLoaded?.Invoke(Data);
            return true;
        }

        return ApplyLoadedJson(PlayerPrefs.GetString(SaveKeys.RingLockSaveV1, string.Empty), false);
    }
#endif

    private static void MigrateSave()
    {
        if (Data == null)
            return;

        // Placeholder for future save schema migrations.
        // Keep this method even when there are no migrations yet: it is the single place
        // where old versions should be upgraded.
        if (Data.version < 1)
            Data.version = 1;

        Data.version = Mathf.Max(Data.version, CurrentSaveVersion);
    }

    private static void NormalizeSave()
    {
        if (Data == null)
        {
            Data = new SaveData();
        }

        MigrateSave();

        Data.coins = Mathf.Max(0, Data.coins);

        Data.currentLevel = Mathf.Max(1, Data.currentLevel);

        if (Data.selectedLevel < 1)
        {
            Data.selectedLevel = Data.currentLevel;
        }

        Data.selectedLevel = Mathf.Clamp(Data.selectedLevel, 1, Data.currentLevel);

        Data.bestScore = Mathf.Max(0, Data.bestScore);
        Data.cooldownUpgradeLevel = Mathf.Clamp(Data.cooldownUpgradeLevel, 0, 2);

        if (Data.bestCoinsEver < 0) Data.bestCoinsEver = 0;
        Data.bestCoinsEver = Mathf.Max(Data.bestCoinsEver, Data.coins);

        if (Data.levelStars == null)
        {
            Data.levelStars = new System.Collections.Generic.List<int>();
        }

        EnsureStarsCapacity(Mathf.Max(Data.currentLevel, Data.selectedLevel));

        for (int i = 0; i < Data.levelStars.Count; i++)
        {
            Data.levelStars[i] = Mathf.Clamp(Data.levelStars[i], 0, 3);
        }

        Data.startTimeUpgradeLevel = Mathf.Clamp(Data.startTimeUpgradeLevel, 0, 2);
        Data.extraTapUpgradeLevel = Mathf.Clamp(Data.extraTapUpgradeLevel, 0, 2);
        Data.perfectBonusUpgradeLevel = Mathf.Clamp(Data.perfectBonusUpgradeLevel, 0, 2);

        if (Data.ownedZoneColors == null) Data.ownedZoneColors = new System.Collections.Generic.List<string>();
        if (Data.ownedHitEffects == null) Data.ownedHitEffects = new System.Collections.Generic.List<string>();

        // equipped должен быть купленным, иначе сбрасываем в дефолт (защита от ручного JSON).
        if (!string.IsNullOrEmpty(Data.equippedZoneColors) && !Data.ownedZoneColors.Contains(Data.equippedZoneColors))
            Data.equippedZoneColors = "";
        if (!string.IsNullOrEmpty(Data.equippedHitEffects) && !Data.ownedHitEffects.Contains(Data.equippedHitEffects))
            Data.equippedHitEffects = "";
    }

    private static void EnsureStarsCapacity(int level)
    {
        if (Data.levelStars == null)
        {
            Data.levelStars = new System.Collections.Generic.List<int>();
        }

        while (Data.levelStars.Count <= level)
        {
            Data.levelStars.Add(0);
        }
    }
}
