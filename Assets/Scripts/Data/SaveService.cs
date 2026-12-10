using System;
using UnityEngine;

public static class SaveService
{
    public static SaveData Data { get; private set; } = new SaveData();

    public static bool IsLoaded { get; private set; }

    private static bool cloudReadDone;

    private static bool loadedFromRealSource;

    private static bool modifiedSinceLoad;
    public static event System.Action<int> OnCoinsRecordBroken;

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

        if (string.IsNullOrEmpty(json))
        {
            json = PlayerPrefs.GetString(SaveKeys.RingLockSaveV1, string.Empty);
        }

        if (string.IsNullOrEmpty(json))
        {
            Data = new SaveData();
            loadedFromRealSource = false;
        }
        else
        {
            try
            {
                Data = JsonUtility.FromJson<SaveData>(json);
                loadedFromRealSource = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("SaveService: save corrupted: " + e.Message);
                Data = new SaveData();
                loadedFromRealSource = false;
            }
        }

        NormalizeSave();

        modifiedSinceLoad = false;
        IsLoaded = true;
        OnLoaded?.Invoke(Data);

        if (cloudReadDone && loadedFromRealSource)
        {
            PushToCloud();
        }
    }

    public static void MarkCloudReadDone()
    {
        if (cloudReadDone)
            return;

        cloudReadDone = true;

        if (!IsLoaded)
            return;

        if (!loadedFromRealSource && !modifiedSinceLoad)
        {
            string cloudJson = PlatformBootstrap.Platform != null
                ? PlatformBootstrap.Platform.LoadProgress(SaveKeys.RingLockSaveV1)
                : null;

            if (!string.IsNullOrEmpty(cloudJson))
            {
                try
                {
                    Data = JsonUtility.FromJson<SaveData>(cloudJson);
                    NormalizeSave();
                    loadedFromRealSource = true;
                    OnLoaded?.Invoke(Data);
                    Debug.Log("SaveService: late cloud read applied over placeholder.");
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("SaveService: late cloud read corrupted: " + e.Message);
                }
            }
        }

        if (loadedFromRealSource || !modifiedSinceLoad)
        {
            PushToCloud();
        }
        else
        {
            Debug.LogWarning(
                "SaveService: cloud arrived late while playing a placeholder save. " +
                "Kept local changes, skipped cloud push to avoid overwrite."
            );
        }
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

        if (Data != null && Data.coins > Data.bestCoinsEver)
        {
            Data.bestCoinsEver = Data.coins;
            OnCoinsRecordBroken?.Invoke((int)Data.bestCoinsEver);
        }

        string json = JsonUtility.ToJson(Data);

        PlayerPrefs.SetString(SaveKeys.RingLockSaveV1, json);
        PlayerPrefs.Save();

        modifiedSinceLoad = true;

        if (cloudReadDone)
        {
            PushToCloud();
        }
    }

    private static void PushToCloud()
    {
        if (PlatformBootstrap.Platform == null)
            return;

        string json = JsonUtility.ToJson(Data);
        PlatformBootstrap.Platform.SaveProgress(SaveKeys.RingLockSaveV1, json);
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