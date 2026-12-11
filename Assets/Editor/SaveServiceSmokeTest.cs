using UnityEditor;
using UnityEngine;

public static class SaveServiceSmokeTest
{
    [MenuItem("Ring Lock/Run Save Smoke Test")]
    public static void Run()
    {
        string key = SaveKeys.RingLockSaveV1;
        bool hadKey = PlayerPrefs.HasKey(key);
        string backup = hadKey ? PlayerPrefs.GetString(key, string.Empty) : string.Empty;

        try
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();

            bool loaded = SaveService.LoadFromPlatform();
            if (!loaded || !SaveService.IsLoaded)
            {
                Debug.LogError("Save smoke test: load failed.");
                return;
            }

            SaveService.Data.coins = 42;
            bool saveCompleted = false;
            bool saveSuccess = false;

            SaveService.Save(success =>
            {
                saveCompleted = true;
                saveSuccess = success;
            });

            if (!saveCompleted || !saveSuccess)
            {
                Debug.LogError("Save smoke test: save was not confirmed.");
                return;
            }

            string json = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(json) || !json.Contains("\"coins\":42"))
            {
                Debug.LogError("Save smoke test: saved JSON does not contain coins=42.");
                return;
            }

            Debug.Log("Save smoke test: PASS");
        }
        finally
        {
            if (hadKey)
                PlayerPrefs.SetString(key, backup);
            else
                PlayerPrefs.DeleteKey(key);

            PlayerPrefs.Save();
        }
    }
}
