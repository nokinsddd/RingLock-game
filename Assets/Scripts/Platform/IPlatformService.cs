using System;

public enum SaveLoadStatus
{
    Success,
    Empty,
    Error,
    NotReady
}

public struct SaveLoadResult
{
    public SaveLoadStatus Status;
    public string Json;
    public string ErrorMessage;

    public static SaveLoadResult Success(string json)
    {
        return new SaveLoadResult
        {
            Status = SaveLoadStatus.Success,
            Json = json ?? string.Empty
        };
    }

    public static SaveLoadResult Empty()
    {
        return new SaveLoadResult
        {
            Status = SaveLoadStatus.Empty,
            Json = string.Empty
        };
    }

    public static SaveLoadResult Error(string error)
    {
        return new SaveLoadResult
        {
            Status = SaveLoadStatus.Error,
            Json = string.Empty,
            ErrorMessage = error ?? "unknown save error"
        };
    }

    public static SaveLoadResult NotReady()
    {
        return new SaveLoadResult
        {
            Status = SaveLoadStatus.NotReady,
            Json = string.Empty
        };
    }
}

public interface IPlatformService
{
    bool IsInitialized { get; }
    bool IsSavesReady { get; }

    void Initialize(Action<bool> onComplete);

    void NotifyGameReady();

    void GameplayStart();
    void GameplayStop();

    void ShowRewardedAd(Action<bool> onRewardReceived);

    void ShowInterstitialAd(Action<bool> onClosed);
    bool CanShowInterstitial();

    string GetPlayerLanguage();

    void SaveProgress(string key, string value, Action<bool> completed);

    SaveLoadResult LoadProgress(string key);
    void SubmitLeaderboardScore(string technoName, int score);
}
