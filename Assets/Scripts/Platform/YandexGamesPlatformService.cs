#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using YG;

public class YandexGamesPlatformService : MonoBehaviour, IPlatformService
{
    private const string RewardId = "RingLockReward";

    private const float SavesTimeoutSeconds = 3f;

    private const float AdStartTimeoutSeconds = 5f;
    private const float AdCloseTimeoutSeconds = 60f;

    public bool IsInitialized => initialized;
    public bool IsSavesReady => initialized && YG2.cloudLoadResolved;

    private bool initialized;
    private bool sdkDataReceived;
    private bool gameReadySent;
    private bool subscribed;

    private Action<bool> initCallback;
    private Coroutine initRoutine;

    private Action<bool> rewardedCallback;
    private bool rewardedFinished;
    private Coroutine rewardTimeoutRoutine;

    private Action<bool> interstitialCallback;
    private Coroutine interstitialRoutine;

    private void Awake()
    {
        SubscribeToSdkEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeFromSdkEvents();
    }

    private void SubscribeToSdkEvents()
    {
        if (subscribed)
            return;

        YG2.onGetSDKData += OnGetSDKData;
        subscribed = true;

        // Если ранний watcher уже поймал событие.
        if (YandexSdkWatcher.DataReceived)
        {
            OnGetSDKData();
        }
    }

    private void UnsubscribeFromSdkEvents()
    {
        if (!subscribed)
            return;

        YG2.onGetSDKData -= OnGetSDKData;
        subscribed = false;
    }

    private void OnGetSDKData()
    {
        sdkDataReceived = true;
    }

    public void Initialize(Action<bool> onComplete)
    {
        initCallback = onComplete;

        if (initialized)
        {
            onComplete?.Invoke(true);
            return;
        }

        SubscribeToSdkEvents();

        if (initRoutine != null)
        {
            StopCoroutine(initRoutine);
        }

        RequestSavesFromPlugin();

        initRoutine = StartCoroutine(InitializeRoutine());
    }

    private void RequestSavesFromPlugin()
    {
        try
        {
            YG.Insides.YGInsides.LoadProgress();

            Debug.Log($"[{Time.realtimeSinceStartup:F2}] YandexGamesPlatformService: YGInsides.LoadProgress called.");
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                "YandexGamesPlatformService: не удалось вызвать YGInsides.LoadProgress. " +
                "Проверь, что импортирован модуль Storage. Ошибка: " + e.Message
            );
        }
    }

    public bool CanShowInterstitial()
    {
        if (!initialized)
            return false;

        if (interstitialCallback != null)
            return false;

        return YG2.isTimerAdvCompleted;
    }

   private IEnumerator InitializeRoutine()
    {
        float timer = 0f;

        while (!sdkDataReceived && timer < SavesTimeoutSeconds)
        {
            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        initialized = true;

        if (!sdkDataReceived)
        {
            Debug.LogWarning(
                $"[{Time.realtimeSinceStartup:F2}] YandexGamesPlatformService: onGetSDKData не пришёл за {SavesTimeoutSeconds} сек. " +
                "Инициализация завершена, но сохранения будут доступны только после ответа PYG Storage."
            );
        }

        initCallback?.Invoke(true);
        initCallback = null;
        initRoutine = null;
    }

    public void SubmitLeaderboardScore(string technoName, int score)
    {
        if (!initialized || string.IsNullOrEmpty(technoName))
            return;

        try
        {
            YG2.SetLeaderboard(technoName, score);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("SetLeaderboard failed name=" + technoName + ": " + e.Message);
        }
    }

    public void NotifyGameReady()
    {
        if (gameReadySent)
            return;

        YG2.GameReadyAPI();

        gameReadySent = true;

        Debug.Log($"[{Time.realtimeSinceStartup:F2}] YandexGamesPlatformService: Game Ready sent.");
    }

    public void GameplayStart()
    {
        if (!initialized)
            return;

        YG2.GameplayStart();
    }

    public void GameplayStop()
    {
        if (!initialized)
            return;

        YG2.GameplayStop();
    }

    public string GetPlayerLanguage()
    {
        string language = null;

        try
        {
            if (YG2.envir != null)
            {
                language = YG2.envir.language;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("YandexGamesPlatformService: не удалось получить язык из YG2.envir. " + e.Message);
        }

        if (string.IsNullOrEmpty(language))
        {
            language = GetFallbackLanguage();
        }

        return language;
    }

    public void SaveProgress(string key, string value, Action<bool> completed)
    {
        if (key != SaveKeys.RingLockSaveV1)
        {
            Debug.LogWarning($"YandexGamesPlatformService: unknown save key '{key}'.");
            completed?.Invoke(false);
            return;
        }

        if (!initialized)
        {
            Debug.LogWarning("YandexGamesPlatformService: save requested before initialization.");
            completed?.Invoke(false);
            return;
        }

        if (!IsSavesReady)
        {
            Debug.LogWarning("YandexGamesPlatformService: save blocked until cloud saves are loaded.");
            completed?.Invoke(false);
            return;
        }

        if (YG2.cloudLoadFailed)
        {
            Debug.LogWarning("YandexGamesPlatformService: save blocked because cloud load failed.");
            completed?.Invoke(false);
            return;
        }

        WriteSaveToPlugin(value, completed);
    }

    private void WriteSaveToPlugin(string json, Action<bool> completed)
    {
        if (YG2.saves == null)
        {
            Debug.LogWarning("YandexGamesPlatformService: YG2.saves == null. Save skipped.");
            completed?.Invoke(false);
            return;
        }

        YG2.saves.ringLockSaveJson = json ?? string.Empty;
        YG2.SaveProgress(success =>
        {
            if (!success)
                Debug.LogWarning("YandexGamesPlatformService: cloud save was not confirmed.");

            completed?.Invoke(success);
        });
    }

    public SaveLoadResult LoadProgress(string key)
    {
        if (key != SaveKeys.RingLockSaveV1)
            return SaveLoadResult.Error("unknown save key");

        if (!initialized || !IsSavesReady)
            return SaveLoadResult.NotReady();

        if (YG2.saves == null)
            return SaveLoadResult.Error("YG2.saves is null");

        if (YG2.cloudLoadFailed)
            return SaveLoadResult.Error("cloud save load failed");

        string json = YG2.saves.ringLockSaveJson;
        return string.IsNullOrEmpty(json)
            ? SaveLoadResult.Empty()
            : SaveLoadResult.Success(json);
    }

    public void ShowRewardedAd(Action<bool> onRewardReceived)
    {
        if (!initialized)
        {
            Debug.LogWarning("YandexGamesPlatformService: rewarded ad requested before initialization.");
            onRewardReceived?.Invoke(false);
            return;
        }

        if (rewardedCallback != null)
        {
            Debug.LogWarning("YandexGamesPlatformService: rewarded ad already in progress.");
            onRewardReceived?.Invoke(false);
            return;
        }

        rewardedCallback = onRewardReceived;
        rewardedFinished = false;

        if (rewardTimeoutRoutine != null)
        {
            StopCoroutine(rewardTimeoutRoutine);
        }

        rewardTimeoutRoutine = StartCoroutine(RewardedTimeoutRoutine());

        YG2.RewardedAdvShow(RewardId, OnRewardedCallback);
    }

    private void OnRewardedCallback()
    {
        CompleteRewarded(true);
    }

    private void CompleteRewarded(bool success)
    {
        if (rewardedFinished)
            return;

        rewardedFinished = true;

        if (rewardTimeoutRoutine != null)
        {
            StopCoroutine(rewardTimeoutRoutine);
            rewardTimeoutRoutine = null;
        }

        var callback = rewardedCallback;
        rewardedCallback = null;

        callback?.Invoke(success);
    }

    private IEnumerator RewardedTimeoutRoutine()
    {
        float timer = 0f;

        while (timer < AdCloseTimeoutSeconds)
        {
            if (rewardedFinished)
                yield break;

            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        CompleteRewarded(false);
    }

    public void ShowInterstitialAd(Action<bool> onClosed)
    {
        if (!initialized)
        {
            Debug.LogWarning("YandexGamesPlatformService: interstitial requested before initialization.");
            onClosed?.Invoke(false);
            return;
        }

        if (interstitialCallback != null)
        {
            Debug.LogWarning("YandexGamesPlatformService: interstitial already in progress.");
            onClosed?.Invoke(false);
            return;
        }

        if (!YG2.isTimerAdvCompleted)
        {
            Debug.Log("YandexGamesPlatformService: interstitial timer not completed. Skipping show.");
            onClosed?.Invoke(false);
            return;
        }

        interstitialCallback = onClosed;

        if (interstitialRoutine != null)
        {
            StopCoroutine(interstitialRoutine);
        }

        interstitialRoutine = StartCoroutine(InterstitialRoutine());

        YG2.InterstitialAdvShow();
    }

    private IEnumerator InterstitialRoutine()
    {
        float startTimer = 0f;
        bool started = false;

        while (startTimer < AdStartTimeoutSeconds)
        {
            if (IsAdActive())
            {
                started = true;
                break;
            }

            startTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!started)
        {
            Debug.Log("YandexGamesPlatformService: interstitial did not start in time.");
            CompleteInterstitial(false);
            yield break;
        }

        float closeTimer = 0f;

        while (IsAdActive() && closeTimer < AdCloseTimeoutSeconds)
        {
            closeTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        CompleteInterstitial(true);
    }

    private bool IsAdActive()
    {
        return YG2.isPauseGame || YG2.nowAdsShow;
    }

    private void CompleteInterstitial(bool success)
    {
        if (interstitialCallback == null)
            return;

        if (interstitialRoutine != null)
        {
            StopCoroutine(interstitialRoutine);
            interstitialRoutine = null;
        }

        var callback = interstitialCallback;
        interstitialCallback = null;

        callback?.Invoke(success);
    }

    private string GetFallbackLanguage()
    {
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Russian:
                return "ru";
            case SystemLanguage.English:
                return "en";
            default:
                return "en";
        }
    }
}
#endif