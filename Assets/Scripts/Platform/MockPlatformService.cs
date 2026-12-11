using System;
using UnityEngine;

public class MockPlatformService : IPlatformService
{
    public bool IsInitialized { get; private set; }
    public bool IsSavesReady => true;

    public void SubmitLeaderboardScore(string technoName, int score)
        => Debug.Log("[MockLeaderboard] SetLeaderboard name=" + technoName + " score=" + score);

    public void Initialize(Action<bool> onComplete)
    {
        IsInitialized = true;
        Debug.Log("[MockPlatform] Initialized");
        onComplete?.Invoke(true);
    }

    public void NotifyGameReady()
    {
        Debug.Log("[MockPlatform] Game Ready");
    }

    public void GameplayStart()
    {
        Debug.Log("[MockPlatform] Gameplay Start");
    }

    public void GameplayStop()
    {
        Debug.Log("[MockPlatform] Gameplay Stop");
    }

    public void ShowRewardedAd(Action<bool> onRewardReceived)
    {
        Debug.Log("[MockPlatform] Rewarded ad: success");
        onRewardReceived?.Invoke(true);
    }

    public void ShowInterstitialAd(Action<bool> onClosed)
    {
        Debug.Log("[MockPlatform] Interstitial ad: closed");
        onClosed?.Invoke(true);
    }

    public string GetPlayerLanguage()
    {
        return "ru";
    }

    public void SaveProgress(string key, string value, Action<bool> completed)
    {
        PlayerPrefs.SetString(key, value ?? string.Empty);
        PlayerPrefs.Save();
        completed?.Invoke(true);
    }

    public SaveLoadResult LoadProgress(string key)
    {
        if (!PlayerPrefs.HasKey(key))
            return SaveLoadResult.Empty();

        return SaveLoadResult.Success(PlayerPrefs.GetString(key, string.Empty));
    }

    public bool CanShowInterstitial()
    {
        return true;
    }
}
