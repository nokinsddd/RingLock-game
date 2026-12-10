using System;

public interface IPlatformService
{
    bool IsInitialized { get; }
    bool IsSavesReady { get; }

    void Initialize(Action<bool> onComplete);

    void NotifyGameReady();

    void ShowRewardedAd(Action<bool> onRewardReceived);

    void ShowInterstitialAd(Action<bool> onClosed);
    bool CanShowInterstitial();

    string GetPlayerLanguage();

    void SaveProgress(string key, string value);

    string LoadProgress(string key);
    void SubmitLeaderboardScore(string technoName, int score);
}