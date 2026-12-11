using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PickController pick;
    [SerializeField] private TapInput tapInput;

    [Header("Result Buttons")]
    [SerializeField] private GameObject winButtonsRoot;
    [SerializeField] private GameObject loseButtonsRoot;

    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button doubleRewardButton;
    [SerializeField] private Button secondChanceButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;


    [Header("Result Button Texts Optional")]
    [SerializeField] private TMP_Text nextLevelButtonText;
    [SerializeField] private TMP_Text doubleRewardButtonText;
    [SerializeField] private TMP_Text secondChanceButtonText;

    [Header("Second Chance Settings")]
    [SerializeField] private float secondChanceTimeBonus = 5f;
    [SerializeField] private int secondChanceTapsBonus = 3;

    [Header("Ring settings")]
    [Tooltip("Центр кольца. Зоны будут спавниться как дети этого объекта.")]
    [SerializeField] private Transform ringCenter;

    [Tooltip("Визуальное кольцо. От него будет получен радиус.")]
    [SerializeField] private Transform ringVisual;

    [Header("Zone Prefabs")]
    [SerializeField] private GameObject successZonePrefab;
    [SerializeField] private GameObject badZonePrefab;

    [Header("Zone Limits")]
    [SerializeField] private int maxSuccessZones = 2;
    [SerializeField] private int maxBadZones = 2;

    [SerializeField] private int startingSuccessZones = 2;
    [SerializeField] private int startingBadZones = 2;

    [Header("Success Zone Random Parameters")]
    [SerializeField] private float minSuccessArcWidth = 45f;
    [SerializeField] private float maxSuccessArcWidth = 75f;

    [Header("Bad Zone Random Parameters")]
    [SerializeField] private float minBadArcWidth = 25f;
    [SerializeField] private float maxBadArcWidth = 45f;

    [SerializeField] private float badZoneLifetime = 5f;
    [SerializeField] private float badZoneRespawnDelay = 3f;

    [Header("Dynamic Zone Behavior")]
    [SerializeField] private bool successShrinksToZero = true;

    [Tooltip("На сколько градусов в секунду сужается успешная зона.")]
    [SerializeField] private float successShrinkSpeed = 10f;

    [Tooltip("Когда ширина успешной зоны становится меньше или равной этому значению, она исчезает и спавнится новая.")]
    [SerializeField] private float successDisappearWidth = 0.5f;

    [SerializeField] private bool badGrowsUntilSuccessIntersection = true;

    [Tooltip("На сколько градусов в секунду растёт плохая зона.")]
    [SerializeField] private float badGrowSpeed = 8f;

    [Tooltip("Максимальная ширина плохой зоны, если рядом нет успешных зон.")]
    [SerializeField] private float badMaxArcWidth = 170f;

    [Tooltip("Минимальный зазор, чтобы плохая зона не влезала в успешную вплотную.")]
    [SerializeField] private float zoneTouchSafetyGap = 0.5f;

    [Tooltip("Нужно ли плохим зонам исчезать по таймеру. Для новой механики обычно лучше false.")]
    [SerializeField] private bool badZonesExpire = false;

    [Header("Spawn Safety")]
    [Tooltip("Минимальное расстояние от спавна зоны до текущей отмычки в градусах.")]
    [SerializeField] private float minDistanceFromPickDegrees = 20f;

    [Tooltip("Если не удалось получить радиус из RingVisual, использовать этот.")]
    [SerializeField] private float fallbackRadius = 3f;

    [Tooltip("Минимальный зазор между зонами в градусах. 0 = зоны не пересекаются, но могут касаться.")]
    [SerializeField] private float minZoneGapDegrees = 15f;

    [Tooltip("Сколько раз пробовать найти свободный угол.")]
    [SerializeField] private int spawnAttempts = 120;

    [Tooltip("Если свободное место не найдено, через сколько секунд попробовать заспавнить зону снова.")]
    [SerializeField] private float spawnRetryDelay = 0.2f;

    [Header("Level Data")]
    [SerializeField] private LevelDatabase levelDatabase;

    [Header("Juice")]
    [SerializeField] private Transform pickTip;

    [Header("Moving Zones")]
    [SerializeField] private bool movingZonesEnabled;
    private int levelMoveDirection = 1;

    [Header("Blinking Zones")]
    [SerializeField] private bool blinkingZonesEnabled;

    [Tooltip("Явный радиус зон. 0 = авто: брать радиус отмычки (Distance центр→pickTip), " +
         "чтобы зоны легли ровно туда, где белая линия. >0 = ручной override в локальных " +
         "единицах ringCenter (обычно = мировым, если scale кольца = 1).")]
    [SerializeField] private float zoneRadius = 0f;

    private LevelConfig currentConfig;
    private int selectedLevel = 1;

    private int tapsLeft;
    private int missedTaps;
    private int badZoneHits;

    private float levelInvisCycle  = 5.5f;
    private float levelInvisHidden = 2f;
    private float levelInvisFade   = 0.75f;

    [Header("UI")]
    [SerializeField] private Text timerText;
    [SerializeField] private Text progressText;
    [SerializeField] private Text LevelText;
    [SerializeField] private Text coinsText;

    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Text resultTitleText;
    [SerializeField] private Text resultRewardText;
    [SerializeField] private TMPro.TMP_Text tapsText;

    [Header("HUD Optimization")]
    [SerializeField] private float hudUpdateInterval = 0.1f;
    private float hudTimer;
    private int lastTimerSeconds = int.MinValue;
    private int lastSuccess = int.MinValue;
    private int lastTarget = int.MinValue;
    private int lastLevel = int.MinValue;
    private int lastCoins = int.MinValue;
    private int lastTaps = int.MinValue;

    [Header("Level")]
    [SerializeField] private int targetSuccess = 10;
    [SerializeField] private float levelDuration = 30f;

    [Header("Balance")]

    [Header("Interstitial Ads")]
    [Tooltip("Минимальный интервал между interstitial, сек. Реклама показывается только после завершения попытки.")]
    [SerializeField] private float interstitialMinInterval = 65f;

    [Tooltip("Панель обратного отсчёта перед interstitial. Может быть null — тогда отсчёт идёт без UI.")]
    [SerializeField] private GameObject interstitialCountdownPanel;
    [SerializeField] private TMP_Text interstitialCountdownText;

    [Tooltip("Сколько секунд показывать отсчёт перед запуском interstitial. Если хочешь рекламу сразу после попытки — поставь 0.")]
    [SerializeField] private float interstitialCountdownSeconds = 2f;

    [Tooltip("Доп. пауза после отсчёта перед реальным ShowInterstitialAd.")]
    [SerializeField] private float interstitialDelayAfterResult = 0f;

    [Header("Interstitial Input Lock")]
    [Tooltip("CanvasGroup на resultPanel. Если пустой — будет добавлен автоматически.")]
    [SerializeField] private CanvasGroup resultCanvasGroup;

    private bool resultInputLocked;
    private bool resultOriginalBlocksRaycasts = true;

    [Header("Campaign Cap")]
    [Tooltip("Фолбэк-максимум уровней, если LevelDatabase не назначен или пуст. " +
            "В релизе максимум берётся из самой базы (MaxLevelId).")]
    [SerializeField] private int maxLevelFallback = 50;

    private Coroutine interstitialRoutine;
    private bool interstitialInProgress;


    private SaveData save;
    private bool levelStarted;
    private bool waitingForSave;
    private float saveWaitTime;

    private GameState state;
    private float timeLeft;
    private int successCount;
    private int brokenPicks;

    private float ringRadius;

    private bool successSpawnScheduled;
    private bool badSpawnScheduled;
    private bool rewardDoubled;
    private bool secondChanceUsed;
    private int lastReward;
    private int lastStars;
    private int perfectHits;

    private readonly List<Zone> activeSuccessZones = new List<Zone>();
    private readonly List<Zone> activeBadZones = new List<Zone>();

    private readonly Queue<Zone> successPool = new Queue<Zone>();
    private readonly Queue<Zone> badPool = new Queue<Zone>();

    private enum GameState
    {
        Tutorial,
        Playing,
        Win,
        Lose
    }

    private void Start()
    {
        BindJuiceActions();
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        if (SaveService.IsLoaded)
        {
            BeginLevel();
            return;
        }

        if (PlatformBootstrap.Instance != null)
        {
            if (PlatformBootstrap.IsPlatformReady)
            {
                HandlePlatformInitialized(true);
                return;
            }

            PlatformBootstrap.Instance.OnInitialized += HandlePlatformInitialized;
        }
        else
        {
            if (!SaveService.LoadFromPlatform())
                SaveService.CreateFallbackSave();

            BeginLevel();
        }
    }

    private void Awake()
    {
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        if (interstitialMinInterval <= 0f)
            interstitialMinInterval = 65f;

        if (interstitialCountdownSeconds < 0f)
            interstitialCountdownSeconds = 0f;

        if (interstitialDelayAfterResult < 0f)
            interstitialDelayAfterResult = 0f;

        InterstitialScheduler.MinIntervalSeconds = interstitialMinInterval;

        if (resultCanvasGroup == null && resultPanel != null)
            resultCanvasGroup = resultPanel.AddComponent<CanvasGroup>();

        if (resultCanvasGroup != null)
            resultOriginalBlocksRaycasts = resultCanvasGroup.blocksRaycasts;
    }

    private void OnDestroy()
    {
        PlatformBootstrap.GameplayStop();
        MusicManager.Instance?.StopTick();

        CancelInterstitial();
        
        if (tapInput != null)
        {
            tapInput.OnTap -= HandleTap;
        }

        if (PlatformBootstrap.Instance != null)
        {
            PlatformBootstrap.Instance.OnInitialized -= HandlePlatformInitialized;
            PlatformBootstrap.Instance.OnSavesReady -= HandleSavesReady;
        }
    }

   private void Update()
    {
        if (waitingForSave)
        {
            saveWaitTime += Time.unscaledDeltaTime;

            if (saveWaitTime >= 10f)
            {
                waitingForSave = false;
                SaveService.CreateFallbackSave();
                BeginLevel();
            }

            return;
        }

        if (state != GameState.Playing)
            return;

        UpdateDynamicZones(Time.deltaTime);

        timeLeft -= Time.deltaTime;

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            Lose();
        }

        hudTimer -= Time.deltaTime;
        if (hudTimer <= 0f)
        {
            hudTimer = Mathf.Max(0.02f, hudUpdateInterval);
            UpdateHUD();
        }
    }

    private void HandlePlatformInitialized(bool success)
    {
        if (TryStartWithSave())
        {
            if (!success)
                Debug.LogWarning("Platform initialization failed in Game scene. Starting with local/default save.");
            return;
        }

        if (PlatformBootstrap.IsSavesReady)
        {
            SaveService.CreateFallbackSave();
            BeginLevel();
            return;
        }

        waitingForSave = true;
        saveWaitTime = 0f;
        if (PlatformBootstrap.Instance != null)
            PlatformBootstrap.Instance.OnSavesReady += HandleSavesReady;
    }

    private void HandleSavesReady()
    {
        if (!waitingForSave)
            return;

        waitingForSave = false;

        if (PlatformBootstrap.Instance != null)
            PlatformBootstrap.Instance.OnSavesReady -= HandleSavesReady;

        if (!TryStartWithSave())
            SaveService.CreateFallbackSave();

        BeginLevel();
    }

    private bool TryStartWithSave()
    {
        if (SaveService.IsLoaded)
            return true;

        if (SaveService.LoadFromPlatform())
            return true;

        if (PlatformBootstrap.IsSavesReady)
        {
            SaveService.CreateFallbackSave();
            return true;
        }

        return false;
    }
    private void BeginLevel()
    {
        if (levelStarted)
            return;

        levelStarted = true;

        save = SaveService.Data;

        if (tapInput != null)
        {
            tapInput.OnTap += HandleTap;
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        if (save != null && !save.tutorialCompleted)
        {
            state = GameState.Tutorial;

            bool shown = TutorialOverlay.Show(
                LocalizationService.Get("tutorial_title"),
                LocalizationService.Get("tutorial_body"),
                LocalizationService.Get("tutorial_ok"),
                () =>
                {
                    if (save != null && !save.tutorialCompleted)
                    {
                        save.tutorialCompleted = true;
                        SaveService.Save();
                    }

                    StartLevel();
                });

            if (!shown)
                StartLevel();

            return;
        }

        StartLevel();
    }

    public void StartLevel()
    {
        StopAllCoroutines();
        CancelInterstitial();
        ClearAllZones();

        successSpawnScheduled = false;
        badSpawnScheduled = false;

        state = GameState.Playing;
        PlatformBootstrap.GameplayStart();

        hudTimer = 0f;
        lastTimerSeconds = int.MinValue;
        lastSuccess = int.MinValue;
        lastTarget = int.MinValue;
        lastLevel = int.MinValue;
        lastCoins = int.MinValue;
        lastTaps = int.MinValue;

        int maxLevel = GetEffectiveMaxLevel();

        selectedLevel = save != null
            ? Mathf.Clamp(save.selectedLevel, 1, maxLevel)
            : 1;

        if (save != null && save.selectedLevel != selectedLevel)
        {
            save.selectedLevel = selectedLevel;
        }

        ApplyLevelConfig();

        timeLeft = levelDuration + GetStartTimeBonus();
        successCount = 0;
        brokenPicks = 0;

        missedTaps = 0;
        badZoneHits = 0;
        perfectHits = 0;

        rewardDoubled = false;
        secondChanceUsed = false;
        lastReward = 0;
        lastStars = 0;

        tapsLeft = currentConfig != null && currentConfig.HasMechanic(LevelMechanic.LimitedTaps)
            ? currentConfig.limitedTaps + GetExtraTapBonus()
            : -1;

        ringRadius = ResolveRingRadius();

        if (pick != null)
        {
            pick.Restore();
            pick.direction = 1;
            pick.SetAngle(0f);
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        SpawnInitialZones();
        UpdateHUD();

        MusicManager.Instance?.PlayGameplay();
    }

    private void ApplyLevelConfig()
    {
        if (levelDatabase != null)
        {
            currentConfig = levelDatabase.GetLevel(selectedLevel);
        }
        else
        {
            currentConfig = LevelConfig.CreateFallback(selectedLevel);
        }

        if (currentConfig == null)
        {
            currentConfig = LevelConfig.CreateFallback(selectedLevel);
        }

        targetSuccess = Mathf.Max(1, currentConfig.targetSuccess);
        levelDuration = Mathf.Max(5f, currentConfig.duration);

        if (pick != null)
        {
            pick.speed = Mathf.Max(10f, currentConfig.pickSpeed);
        }

        maxSuccessZones = Mathf.Max(1, currentConfig.maxSuccessZones);

        bool hasBadZones = currentConfig.HasMechanic(LevelMechanic.BadZones);
        maxBadZones = hasBadZones ? Mathf.Max(0, currentConfig.maxBadZones) : 0;

        minSuccessArcWidth = Mathf.Clamp(currentConfig.successMinWidth, 5f, 170f);
        maxSuccessArcWidth = Mathf.Clamp(currentConfig.successMaxWidth, minSuccessArcWidth + 1f, 170f);

        minBadArcWidth = Mathf.Clamp(currentConfig.badMinWidth, 5f, 170f);
        maxBadArcWidth = Mathf.Clamp(currentConfig.badMaxWidth, minBadArcWidth + 1f, 170f);

        bool hasShrinking = currentConfig.HasMechanic(LevelMechanic.ShrinkingSuccess);
        successShrinkSpeed = hasShrinking ? Mathf.Max(0f, currentConfig.successShrinkSpeed) : 0f;

        bool hasGrowing = currentConfig.HasMechanic(LevelMechanic.GrowingBad);
        badGrowSpeed = hasGrowing ? Mathf.Max(0f, currentConfig.badGrowSpeed) : 0f;

        bool hasMoving = currentConfig.HasMechanic(LevelMechanic.MovingZones);
        movingZonesEnabled = hasMoving;

        levelMoveDirection = UnityEngine.Random.value < 0.5f ? -1 : 1;

        bool hasBlinking = currentConfig.HasMechanic(LevelMechanic.BlinkingZones);
        blinkingZonesEnabled = hasBlinking;

        float cCycle  = currentConfig.invisCycle;
        float cHidden = currentConfig.invisHidden;
        float cFade   = currentConfig.invisFade;

        levelInvisCycle  = cCycle  > 0.3f ? cCycle  : 5.5f;
        levelInvisHidden = cHidden >= 0f  ? cHidden : 2f;
        levelInvisFade   = cFade   >= 0.05f ? cFade : 0.75f;
    }

    private float GetStartTimeBonus()
    {
        if (save == null) return 0f;
        return save.startTimeUpgradeLevel * 3f;   // +3 сек за уровень
    }

    private int GetExtraTapBonus()
    {
        if (save == null) return 0;
        return save.extraTapUpgradeLevel;          // +1 тап за уровень
    }

    private float GetPerfectBonusPercent()
    {
        if (save == null) return 0f;
        return save.perfectBonusUpgradeLevel * 10f; // +10% за уровень
    }

    private int GetEffectiveMaxLevel()
    {
        if (levelDatabase != null)
        {
            int dbMax = levelDatabase.MaxLevelId;

            if (dbMax > 0)
                return dbMax;
        }

        return Mathf.Max(1, maxLevelFallback);
    }

    private void CancelInterstitial()
    {
        if (interstitialRoutine != null)
        {
            StopCoroutine(interstitialRoutine);
            interstitialRoutine = null;
        }

        if (interstitialInProgress)
        {
            interstitialInProgress = false;
            InterstitialScheduler.Cancel();
        }

        HideInterstitialCountdown();
        UnlockResultInput();
    }

    private bool CanShowInterstitialNow()
    {
        return PlatformBootstrap.IsPlatformReady &&
            PlatformBootstrap.Platform != null &&
            PlatformBootstrap.Platform.CanShowInterstitial();
    }

    private void LockResultInput()
    {
        if (resultCanvasGroup == null)
            return;

        resultCanvasGroup.interactable = false;
        resultCanvasGroup.blocksRaycasts = true;
        resultInputLocked = true;
    }

    private void UnlockResultInput()
    {
        if (!resultInputLocked)
            return;

        resultInputLocked = false;

        if (resultCanvasGroup != null)
        {
            resultCanvasGroup.interactable = true;
            resultCanvasGroup.blocksRaycasts = resultOriginalBlocksRaycasts;
        }
    }

    private void FinishInterstitial(bool success)
    {
        interstitialRoutine = null;

        if (interstitialInProgress)
        {
            interstitialInProgress = false;
            InterstitialScheduler.Complete();
        }

        HideInterstitialCountdown();
        UnlockResultInput();

    }

    private void SetInterstitialPreparingText()
    {
        if (interstitialCountdownText == null)
            return;

        interstitialCountdownText.text = "...";
    }

    private void ScheduleInterstitialCheck()
    {
        CancelInterstitial();

        if (!InterstitialScheduler.CanShow())
            return;

        if (!CanShowInterstitialNow())
            return;

        LockResultInput();
        interstitialRoutine = StartCoroutine(InterstitialCountdownRoutine());
    }

    public void Restart()
    {
        if (!levelStarted)
        {
            BeginLevel();
            return;
        }

        StartLevel();
    }

    private void SpawnInitialZones()
    {
        int successToSpawn = Mathf.Clamp(startingSuccessZones, 0, maxSuccessZones);
        int badToSpawn = Mathf.Clamp(startingBadZones, 0, maxBadZones);

        for (int i = 0; i < successToSpawn; i++)
        {
            SpawnSuccessZone();
        }

        for (int i = 0; i < badToSpawn; i++)
        {
            SpawnBadZone();
        }
    }

    private void HandleTap()
    {
        if (!levelStarted)
            return;

        if (state != GameState.Playing)
            return;

        if (save == null)
            return;

        if (pick == null || pick.isBroken)
            return;

        if (tapsLeft == 0)
        {
            Lose();
            return;
        }

        tapsLeft--;

        Zone hitZone = GetHitZone();

        if (hitZone == null)
        {
            Miss();
            return;
        }

        if (hitZone.type == ZoneType.Bad)
        {
            HitBadZone(hitZone);
            return;
        }

        HitSuccessZone(hitZone);
    }

    private Zone GetHitZone()
    {
        if (pick == null)
            return null;

        for (int i = 0; i < activeBadZones.Count; i++)
        {
            Zone zone = activeBadZones[i];

            if (zone != null && zone.IsHitBy(pick.angle))
            {
                return zone;
            }
        }

        for (int i = 0; i < activeSuccessZones.Count; i++)
        {
            Zone zone = activeSuccessZones[i];

            if (zone != null && zone.IsHitBy(pick.angle))
            {
                return zone;
            }
        }

        return null;
    }

    private void HitSuccessZone(Zone zone)
    {
        if (zone == null)
            return;

        bool perfect = pick != null && zone.IsPerfectHit(pick.angle);

        if (perfect)
        {
            perfectHits++;
        }

        successCount++;

        if (pick != null)
        {
            pick.Reverse();
        }

        JuiceManager.Instance?.PlaySuccess(GetEffectPosition(), perfect);

        RemoveZone(zone);

        if (successCount >= targetSuccess)
        {
            Win();
            return;
        }

        SpawnSuccessZone();
    }

    private void HitBadZone(Zone zone)
    {
        if (zone == null)
            return;

        badZoneHits++;

        bool progressLost = currentConfig != null &&
                            currentConfig.nodeType == LevelNodeType.Boss;

        float penalty = currentConfig != null
            ? currentConfig.badZoneTimePenalty
            : 1.5f;

        JuiceManager.Instance?.PlayBad(GetEffectPosition(), penalty, progressLost);

        BreakPick();

        timeLeft = Mathf.Max(0f, timeLeft - penalty);

        if (progressLost)
        {
            successCount = Mathf.Max(0, successCount - 1);
        }

        RemoveZone(zone);

        StartCoroutine(ScheduleBadZoneRespawn());

        if (timeLeft <= 0f)
        {
            Lose();
        }
    }

    private void Miss()
    {
        missedTaps++;

        JuiceManager.Instance?.PlayMiss(GetEffectPosition());

        BreakPick();

        if (tapsLeft == 0)
        {
            Lose();
        }
    }

    private Vector3 GetEffectPosition()
    {
        if (pickTip != null)
            return pickTip.position;

        if (pick != null)
            return pick.transform.position;

        return Vector3.zero;
    }

    private void BreakPick()
    {
        if (pick == null || pick.isBroken)
            return;

        brokenPicks++;

        float cooldown = save != null
            ? save.GetPickCooldownSeconds()
            : 2f;

        pick.Break(cooldown);
    }

    private void SpawnSuccessZone()
    {
        if (state != GameState.Playing)
            return;

        if (activeSuccessZones.Count >= maxSuccessZones)
            return;

        if (!TryGetValidSuccessZoneAngle(out float angle, out float width))
        {
            ScheduleSuccessZoneRetry();
            return;
        }

        Zone zone = GetZoneFromPool(isBad: false);

        if (zone == null)
            return;

        zone.Configure(
            ZoneType.Success,
            angle,
            ringRadius,
            width
        );

        zone.SetPerfectZoneSettings(
            currentConfig != null && currentConfig.enablePerfectZones,
            currentConfig != null ? currentConfig.perfectZoneScale : 0.333f,
            currentConfig != null ? currentConfig.perfectMinArcWidth : 0f,
            currentConfig != null ? currentConfig.perfectEligibleMinWidth : 0f
        );

        float moveSpd = currentConfig != null ? currentConfig.movingZoneSpeed : 0f;

        zone.SetMoveSettings(movingZonesEnabled, moveSpd, levelMoveDirection);
        zone.SetInvisibility(
            blinkingZonesEnabled,
            levelInvisCycle,
            levelInvisHidden,
            levelInvisFade);

        activeSuccessZones.Add(zone);
    }

    private void SpawnBadZone()
    {
        if (state != GameState.Playing)
            return;

        if (activeBadZones.Count >= maxBadZones)
            return;

        if (!TryGetValidBadZoneAngle(out float angle, out float width))
        {
            ScheduleBadZoneRetry();
            return;
        }

        Zone zone = GetZoneFromPool(isBad: true);

        if (zone == null)
            return;

        zone.Configure(
            ZoneType.Bad,
            angle,
            ringRadius,
            width
        );

        float moveSpd = currentConfig != null ? currentConfig.movingZoneSpeed : 0f;

        zone.SetMoveSettings(movingZonesEnabled, moveSpd, levelMoveDirection);

        zone.SetInvisibility(
            false,
            levelInvisCycle,
            levelInvisHidden,
            levelInvisFade);

        activeBadZones.Add(zone);

        if (badZonesExpire)
        {
            StartCoroutine(BadZoneLifecycle(zone, badZoneLifetime));
        }
    }
    private void ScheduleSuccessZoneRetry()
    {
        if (successSpawnScheduled)
            return;

        successSpawnScheduled = true;
        StartCoroutine(RetrySpawnSuccessZoneRoutine());
    }

    private void ScheduleBadZoneRetry()
    {
        if (badSpawnScheduled)
            return;

        badSpawnScheduled = true;
        StartCoroutine(RetrySpawnBadZoneRoutine());
    }

    private IEnumerator RetrySpawnSuccessZoneRoutine()
    {
        yield return new WaitForSeconds(spawnRetryDelay);

        successSpawnScheduled = false;

        if (state == GameState.Playing)
        {
            SpawnSuccessZone();
        }
    }

    private float GetPickAngle()
    {
        if (pick != null)
        {
            return pick.transform.eulerAngles.z;
        }

        return 0f;
    }

    private IEnumerator RetrySpawnBadZoneRoutine()
    {
        yield return new WaitForSeconds(spawnRetryDelay);

        badSpawnScheduled = false;

        if (state == GameState.Playing)
        {
            SpawnBadZone();
        }
    }

    private Zone GetZoneFromPool(bool isBad)
    {
        GameObject prefab = isBad ? badZonePrefab : successZonePrefab;
        Queue<Zone> pool = isBad ? badPool : successPool;

        if (prefab == null)
        {
            Debug.LogError($"Prefab for {(isBad ? "bad" : "success")} zone is not assigned.");
            return null;
        }

        if (ringCenter == null)
        {
            Debug.LogError("RingCenter is not assigned in GameManager.");
            return null;
        }

        Zone zone = null;

        if (pool.Count > 0)
        {
            zone = pool.Dequeue();

            if (zone == null || zone.gameObject == null)
            {
                zone = null;
            }
        }

        if (zone == null)
        {
            GameObject instance = Instantiate(prefab, ringCenter);

            zone = instance.GetComponent<Zone>();

            if (zone == null)
            {
                zone = instance.GetComponentInChildren<Zone>(true);
            }

            if (zone == null)
            {
                Debug.LogError($"Prefab '{prefab.name}' does not contain Zone component.");
                Destroy(instance);
                return null;
            }
        }

        zone.gameObject.SetActive(true);
        zone.transform.SetParent(ringCenter, false);
        zone.transform.localPosition = Vector3.zero;
        zone.transform.localScale = Vector3.one;

        return zone;
    }

    private void RemoveZone(Zone zone)
    {
        if (zone == null)
            return;

        bool isBad = zone.type == ZoneType.Bad;

        if (isBad)
        {
            if (activeBadZones.Remove(zone))
            {
                DespawnZone(zone, true);
            }
        }
        else
        {
            if (activeSuccessZones.Remove(zone))
            {
                DespawnZone(zone, false);
            }
        }
    }

    private void DespawnZone(Zone zone, bool isBad)
    {
        if (zone == null)
            return;

        zone.gameObject.SetActive(false);

        if (isBad)
        {
            badPool.Enqueue(zone);
        }
        else
        {
            successPool.Enqueue(zone);
        }
    }

    private void ClearAllZones()
    {
        while (activeSuccessZones.Count > 0)
        {
            Zone zone = activeSuccessZones[0];
            activeSuccessZones.RemoveAt(0);
            DespawnZone(zone, false);
        }

        while (activeBadZones.Count > 0)
        {
            Zone zone = activeBadZones[0];
            activeBadZones.RemoveAt(0);
            DespawnZone(zone, true);
        }
    }

    private IEnumerator BadZoneLifecycle(Zone zone, float lifetime)
    {
        yield return new WaitForSeconds(lifetime);

        if (state != GameState.Playing)
            yield break;

        if (zone == null)
            yield break;

        if (!activeBadZones.Contains(zone))
            yield break;

        RemoveZone(zone);

        yield return new WaitForSeconds(badZoneRespawnDelay);

        if (state == GameState.Playing && activeBadZones.Count < maxBadZones)
        {
            SpawnBadZone();
        }
    }

    private IEnumerator ScheduleBadZoneRespawn()
    {
        yield return new WaitForSeconds(badZoneRespawnDelay);

        if (state == GameState.Playing && activeBadZones.Count < maxBadZones)
        {
            SpawnBadZone();
        }
    }

    private bool TryGetValidSuccessZoneAngle(out float angle, out float width)
    {
        return TryGetValidZoneAngle(ZoneType.Success, out angle, out width);
    }

    private bool TryGetValidBadZoneAngle(out float angle, out float width)
    {
        return TryGetValidZoneAngle(ZoneType.Bad, out angle, out width);
    }

    private bool TryGetValidZoneAngle(ZoneType type, out float angle, out float width)
    {
        angle = 0f;
        width = 0f;

        float minWidth = type == ZoneType.Success
            ? minSuccessArcWidth
            : minBadArcWidth;

        float maxWidth = type == ZoneType.Success
            ? maxSuccessArcWidth
            : maxBadArcWidth;

        for (int attempt = 0; attempt < spawnAttempts; attempt++)
        {
            float candidateWidth = UnityEngine.Random.Range(minWidth, maxWidth);
            float candidateAngle = UnityEngine.Random.Range(0f, 360f);

            if (IsZoneAngleValid(candidateAngle, candidateWidth))
            {
                angle = NormalizeAngle(candidateAngle);
                width = candidateWidth;
                return true;
            }
        }

        return false;
    }

    private bool IsZoneAngleValid(float candidateAngle, float candidateWidth)
    {
        float halfWidth = candidateWidth * 0.5f;

        // Не спавним слишком близко к текущей позиции отмычки.
        if (pick != null && minDistanceFromPickDegrees > 0f)
        {
            float requiredPickDistance = halfWidth + minDistanceFromPickDegrees;
            float actualPickDistance = Mathf.Abs(Mathf.DeltaAngle(candidateAngle, pick.angle));

            if (actualPickDistance < requiredPickDistance)
                return false;
        }

        // Проверяем пересечение с активными успешными зонами.
        for (int i = 0; i < activeSuccessZones.Count; i++)
        {
            Zone zone = activeSuccessZones[i];

            if (zone == null)
                continue;

            if (ZonesOverlap(
                    candidateAngle,
                    candidateWidth,
                    zone.CenterAngle,
                    zone.arcWidth,
                    minZoneGapDegrees))
            {
                return false;
            }
        }

        // Проверяем пересечение с активными плохими зонами.
        for (int i = 0; i < activeBadZones.Count; i++)
        {
            Zone zone = activeBadZones[i];

            if (zone == null)
                continue;

            if (ZonesOverlap(
                    candidateAngle,
                    candidateWidth,
                    zone.CenterAngle,
                    zone.arcWidth,
                    minZoneGapDegrees))
            {
                return false;
            }
        }

        return true;
    }

    private bool ZonesOverlap(
        float angle1,
        float width1,
        float angle2,
        float width2,
        float gap)
    {
        float distance = Mathf.Abs(Mathf.DeltaAngle(angle1, angle2));

        float requiredDistance =
            width1 * 0.5f +
            width2 * 0.5f +
            gap;

        return distance < requiredDistance;
    }

    private float ResolveRingRadius()
    {
        // 1. Ручной override.
        if (zoneRadius > 0.001f)
            return zoneRadius;

        // 2. Радиус отмычки = расстояние от центра кольца до кончика отмычки.
        //    Это и есть «там же, где белая линия»: зоны встают на игровую окружность,
        //    а НЕ на внешний край декора-кольца (раньше отсюда и был вылет наружу).
        //    Вращение pick вокруг центра не меняет это расстояние, поэтому радиус стабилен.
        if (ringCenter != null && pickTip != null)
        {
            float dist = Vector3.Distance(ringCenter.position, pickTip.position);

            // Перевод мировых единиц в локальные ringCenter (зоны — его дети,
            // дуга LineRenderer строится в локальных координатах зоны).
            float scale = ringCenter.lossyScale.x;
            if (scale > 0.001f)
                dist /= scale;

            if (dist > 0.001f)
                return dist;
        }

        // 3. Фолбэк.
        return fallbackRadius;
    }

    private float NormalizeAngle(float value)
    {
        value %= 360f;

        if (value < 0f)
        {
            value += 360f;
        }

        return value;
    }

    private void Win()
    {
        state = GameState.Win;
        PlatformBootstrap.GameplayStop();

        MusicManager.Instance?.StopTick();

        int stars = CalculateStars();

        int reward = CalculateReward();
        reward = ApplyStarReward(reward, stars);

        lastReward = reward;
        lastStars = stars;

        if (save != null)
        {
            save.coins += reward;

            SaveService.SetStars(selectedLevel, stars);

            int maxLevel = GetEffectiveMaxLevel();
            bool unlockedNewLevel = false;

            if (selectedLevel >= save.currentLevel && selectedLevel < maxLevel)
            {
                save.currentLevel++;
                unlockedNewLevel = true;
            }

            if (unlockedNewLevel)
            {
                save.selectedLevel = save.currentLevel;
            }
            else
            {
                save.selectedLevel = selectedLevel;
            }

            SaveService.Save();
        }

        JuiceManager.Instance?.PlayWin(GetEffectPosition());

       ShowResult(true, reward, stars, perfectHits);

        ScheduleInterstitialCheck();
    }

    private int CalculateStars()
    {
        int stars = 1;

        if (brokenPicks == 1)
        {
            stars = 2;
        }

        if (brokenPicks == 0 && missedTaps == 0 && badZoneHits == 0)
        {
            stars = 3;
        }

        return stars;
    }

    private int ApplyStarReward(int baseReward, int stars)
    {
        float multiplier = 1f;

        if (stars == 2)
        {
            multiplier = 1.3f;
        }
        else if (stars == 3)
        {
            multiplier = 1.6f;
        }

        return Mathf.Max(1, Mathf.RoundToInt(baseReward * multiplier));
    }

        public void OnquitClicked()
    {
        SceneManager.LoadScene("Menu");
    }

    private void Lose()
    {
        state = GameState.Lose;
        PlatformBootstrap.GameplayStop();

        MusicManager.Instance?.StopTick();

        JuiceManager.Instance?.PlayLose(GetEffectPosition());

        ShowResult(false, 0, 0);

        ScheduleInterstitialCheck();
    }

    private int CalculateReward()
    {
        if (currentConfig == null)
            return 10;

        int baseReward = Mathf.Max(1, currentConfig.baseReward);

        float perPerfect = currentConfig.perfectHitRewardPercent + GetPerfectBonusPercent();
        float maxPercent = currentConfig.maxPerfectHitRewardPercent + GetPerfectBonusPercent();

        float perfectPercent = perfectHits * perPerfect;
        perfectPercent = Mathf.Clamp(perfectPercent, 0f, maxPercent);

        float perfectMultiplier = 1f + perfectPercent / 100f;

        float bossMultiplier = 1f;

        if (currentConfig.nodeType == LevelNodeType.Boss)
        {
            bossMultiplier = Mathf.Max(1f, currentConfig.bossRewardMultiplier);
        }

        float total = baseReward * perfectMultiplier * bossMultiplier;

        return Mathf.Max(1, Mathf.RoundToInt(total));
    }

    private void ShowResult(bool isWin, int reward, int stars, int perfect = 0)
    {
        if (resultPanel == null)
            return;

        resultPanel.SetActive(true);

        HideInterstitialCountdown();

        if (isWin)
            MusicManager.Instance?.PlayWin();
        else
            MusicManager.Instance?.PlayLose();

        if (resultTitleText != null)
        {
            resultTitleText.text = isWin
                ? LocalizationService.Get("win_title")
                : LocalizationService.Get("lose_title");
        }

        if (resultRewardText != null)
        {
            if (isWin)
            {
                string starsText = stars > 0
                    ?new string('*', stars)
                    : string.Empty;

                string perfectText = perfect > 0
                    ?LocalizationService.Format("perfect_count", perfect)
                    : string.Empty;

                resultRewardText.text =
                    LocalizationService.Format("reward_summary", reward) +
                    "\n" +
                    perfectText +
                    "\n" +
                    starsText;
            }
            else
            {
                resultRewardText.text = LocalizationService.Get("lose_message");
            }
        }

        if (winButtonsRoot != null)
        {
            winButtonsRoot.SetActive(isWin);
        }

        if (loseButtonsRoot != null)
        {
            loseButtonsRoot.SetActive(!isWin);
        }

        RefreshResultButtons();
        UpdateHUD();
    }

    private void RefreshResultButtons()
    {
        bool adsReady = PlatformBootstrap.IsPlatformReady && PlatformBootstrap.Platform != null;

        if (nextLevelButton != null)
        {
            bool canGoNext = CanGoNextLevel();

            // Полностью скрываем кнопку, когда следующего уровня нет.
            nextLevelButton.gameObject.SetActive(canGoNext);
            nextLevelButton.interactable = canGoNext;

            if (canGoNext)
            {
                SetButtonText(
                    nextLevelButtonText,
                    nextLevelButton,
                    LocalizationService.Get("next_level"));
            }
        }

        if (doubleRewardButton != null)
        {
            bool shouldShowDoubleReward = state == GameState.Win && (adsReady || rewardDoubled);

            doubleRewardButton.gameObject.SetActive(shouldShowDoubleReward);
            doubleRewardButton.interactable = shouldShowDoubleReward && !rewardDoubled && adsReady;

            string doubleText = rewardDoubled
                ? LocalizationService.Get("reward_received")
                : LocalizationService.Get("double_reward");

            SetButtonText(doubleRewardButtonText, doubleRewardButton, doubleText);
        }

        if (secondChanceButton != null)
        {
            bool shouldShowSecondChance = state == GameState.Lose && (adsReady || secondChanceUsed);

            secondChanceButton.gameObject.SetActive(shouldShowSecondChance);
            secondChanceButton.interactable = shouldShowSecondChance && !secondChanceUsed && adsReady;

            string secondText = secondChanceUsed
                ? LocalizationService.Get("used")
                : LocalizationService.Get("second_chance");

            SetButtonText(secondChanceButtonText, secondChanceButton, secondText);
        }
    }

    private bool CanGoNextLevel()
    {
        if (save == null)
            return false;

        int maxLevel = GetEffectiveMaxLevel();

        // За последним уровнем следующего нет никогда.
        if (selectedLevel >= maxLevel)
            return false;

        return selectedLevel + 1 <= save.currentLevel;
    }

    public void OnNextLevelClicked()
    {
        if (state != GameState.Win)
            return;

        if (!CanGoNextLevel())
            return;

        int nextLevel = selectedLevel + 1;

        if (save != null)
        {
            save.selectedLevel = nextLevel;
            SaveService.Save();
        }

        StartLevel();
    }

    public void OnDoubleRewardClicked()
    {
        if (state != GameState.Win)
            return;

        if (rewardDoubled)
            return;

        var platform = PlatformBootstrap.Platform;

        if (platform == null || !PlatformBootstrap.IsPlatformReady)
            return;

        if (doubleRewardButton != null)
        {
            doubleRewardButton.interactable = false;
        }

        CancelInterstitial();

        platform.ShowRewardedAd(success =>
        {
            if (success && !rewardDoubled && state == GameState.Win)
            {
                rewardDoubled = true;

                if (save != null)
                {
                    save.coins += lastReward;
                    SaveService.Save();
                }

                if (resultRewardText != null)
                {
                    int totalReward = lastReward * 2;
                    string starsText = lastStars > 0 ? " | " + new string('*', lastStars) : string.Empty;
                    resultRewardText.text = LocalizationService.Format("reward_summary", totalReward) + starsText;
                }

                UpdateHUD();
            }

            RefreshResultButtons();
        });
    }

    public void OnSecondChanceClicked()
    {
        if (state != GameState.Lose)
            return;

        if (secondChanceUsed)
            return;

        var platform = PlatformBootstrap.Platform;

        if (platform == null || !PlatformBootstrap.IsPlatformReady)
            return;

        if (secondChanceButton != null)
        {
            secondChanceButton.interactable = false;
        }

        CancelInterstitial();

        platform.ShowRewardedAd(success =>
        {
            if (success && !secondChanceUsed && state == GameState.Lose)
            {
                secondChanceUsed = true;
                ReviveAfterSecondChance();
            }
            else
            {
                RefreshResultButtons();
            }
        });
    }

    private void ReviveAfterSecondChance()
    {
        state = GameState.Playing;
        PlatformBootstrap.GameplayStart();

        MusicManager.Instance?.PlayGameplay();

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        if (pick != null)
        {
            pick.Restore();
        }

        timeLeft += secondChanceTimeBonus;

        if (currentConfig != null && currentConfig.HasMechanic(LevelMechanic.LimitedTaps))
        {
            tapsLeft = Mathf.Max(0, tapsLeft) + secondChanceTapsBonus;
        }

        if (activeSuccessZones != null && activeSuccessZones.Count == 0)
        {
            SpawnSuccessZone();
        }

        UpdateHUD();
    }

    private void SetButtonText(TMP_Text assignedText, Button button, string text)
    {
        if (assignedText != null)
        {
            assignedText.text = text;
            return;
        }

        if (button != null)
        {
            TMP_Text childText = button.GetComponentInChildren<TMP_Text>(true);

            if (childText != null)
            {
                childText.text = text;
            }
        }
    }

    private IEnumerator InterstitialCountdownRoutine()
    {
        interstitialInProgress = true;
        InterstitialScheduler.Begin();

        ShowInterstitialCountdown();
        LockResultInput();

        float duration = Mathf.Max(0f, interstitialCountdownSeconds);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (state != GameState.Win && state != GameState.Lose)
            {
                FinishInterstitial(false);
                yield break;
            }

            if (resultPanel == null || !resultPanel.activeSelf)
            {
                FinishInterstitial(false);
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            UpdateInterstitialCountdownText(duration - elapsed);
            yield return null;
        }

        SetInterstitialPreparingText();

        if (interstitialDelayAfterResult > 0f)
            yield return new WaitForSecondsRealtime(interstitialDelayAfterResult);

        if (state != GameState.Win && state != GameState.Lose)
        {
            FinishInterstitial(false);
            yield break;
        }

        if (!CanShowInterstitialNow())
        {
            FinishInterstitial(false);
            yield break;
        }

        var platform = PlatformBootstrap.Platform;
        if (platform == null || !PlatformBootstrap.IsPlatformReady)
        {
            FinishInterstitial(false);
            yield break;
        }

        InterstitialScheduler.MarkAttempted();

        platform.ShowInterstitialAd(success =>
        {
            FinishInterstitial(success);
        });
    }

    private void ShowInterstitialCountdown()
    {
        if (interstitialCountdownPanel != null)
            interstitialCountdownPanel.SetActive(true);

        UpdateInterstitialCountdownText(interstitialCountdownSeconds);
    }

    private void HideInterstitialCountdown()
    {
        if (interstitialCountdownPanel != null)
            interstitialCountdownPanel.SetActive(false);
    }

    private void UpdateInterstitialCountdownText(float remaining)
    {
        if (interstitialCountdownText == null)
            return;

        int secs = Mathf.CeilToInt(Mathf.Max(0f, remaining));
        if (secs < 1)
            return; // не показываем 0 — оставим последнее "1" до скрытия панели

        interstitialCountdownText.text = LocalizationService.Format("interstitial_countdown", secs);
    }

    private void UpdateHUD()
    {
        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(timeLeft);
            if (seconds != lastTimerSeconds)
            {
                timerText.text = seconds.ToString();
                lastTimerSeconds = seconds;
            }
        }

        if (progressText != null && (successCount != lastSuccess || targetSuccess != lastTarget))
        {
            progressText.text = successCount + "/" + targetSuccess;
            lastSuccess = successCount;
            lastTarget = targetSuccess;
        }

        if (LevelText != null && selectedLevel != lastLevel)
        {
            LevelText.text = LocalizationService.Format("selected_level", selectedLevel);
            lastLevel = selectedLevel;
        }

        if (coinsText != null && save != null && save.coins != lastCoins)
        {
            coinsText.text = save.coins.ToString();
            lastCoins = save.coins;
        }

        if (tapsText != null)
        {
            bool showTaps = currentConfig != null && currentConfig.HasMechanic(LevelMechanic.LimitedTaps);

            if (tapsText.gameObject.activeSelf != showTaps)
            {
                tapsText.gameObject.SetActive(showTaps);
            }

            if (showTaps && tapsLeft != lastTaps)
            {
                tapsText.text = LocalizationService.Format("taps_count", Mathf.Max(0, tapsLeft));
                lastTaps = tapsLeft;
            }
        }
    }

    private void UpdateDynamicZones(float deltaTime)
    {
        UpdateSuccessZones(deltaTime);
        UpdateBadZones(deltaTime);
    }

    private void UpdateSuccessZones(float deltaTime)
    {
        for (int i = activeSuccessZones.Count - 1; i >= 0; i--)
        {
            Zone zone = activeSuccessZones[i];

            if (zone == null)
            {
                activeSuccessZones.RemoveAt(i);
                continue;
            }

            if (!successShrinksToZero)
                continue;

            float newWidth = zone.arcWidth - successShrinkSpeed * deltaTime;

            if (newWidth <= successDisappearWidth)
            {
                RemoveZone(zone);

                if (state == GameState.Playing && successCount < targetSuccess)
                {
                    SpawnSuccessZone();
                }

                continue;
            }

            zone.SetArcWidth(newWidth);
        }
    }

    private void UpdateBadZones(float deltaTime)
    {
        for (int i = activeBadZones.Count - 1; i >= 0; i--)
        {
            Zone zone = activeBadZones[i];

            if (zone == null)
            {
                activeBadZones.RemoveAt(i);
                continue;
            }

            if (!badGrowsUntilSuccessIntersection)
                continue;

            float maxWidth = CalculateMaxBadWidth(zone);

            float grownWidth = zone.arcWidth + badGrowSpeed * deltaTime;

            float newWidth = Mathf.Min(grownWidth, maxWidth);
            newWidth = Mathf.Min(newWidth, badMaxArcWidth);

            // Не даём плохой зоне уменьшаться, если вдруг maxWidth стал меньше текущего.
            // Она просто перестаёт расти.
            if (newWidth < zone.arcWidth)
            {
                newWidth = zone.arcWidth;
            }

            if (newWidth > 0.01f)
            {
                zone.SetArcWidth(newWidth);
            }
        }
    }

    private float CalculateMaxBadWidth(Zone badZone)
    {
        if (badZone == null)
        {
            return 0f;
        }

        float maxWidth = badMaxArcWidth;

        for (int i = 0; i < activeSuccessZones.Count; i++)
        {
            Zone successZone = activeSuccessZones[i];

            if (successZone == null)
            {
                continue;
            }

            float distance = Mathf.Abs(
                Mathf.DeltaAngle(badZone.CenterAngle, successZone.CenterAngle)
            );

            float allowedFullWidth =
                2f *
                (
                    distance -
                    successZone.HalfWidth -
                    zoneTouchSafetyGap
                );

            if (allowedFullWidth < maxWidth)
            {
                maxWidth = allowedFullWidth;
            }
        }

        for (int i = 0; i < activeBadZones.Count; i++)
        {
            Zone otherBadZone = activeBadZones[i];

            if (otherBadZone == null || otherBadZone == badZone)
            {
                continue;
            }

            float distance = Mathf.Abs(
                Mathf.DeltaAngle(badZone.CenterAngle, otherBadZone.CenterAngle)
            );

            float allowedFullWidth =
                2f *
                (
                    distance -
                    otherBadZone.HalfWidth -
                    zoneTouchSafetyGap
                );

            if (allowedFullWidth < maxWidth)
            {
                maxWidth = allowedFullWidth;
            }
        }

        return Mathf.Max(0f, maxWidth);
    }

    private void BindJuiceActions()
    {
        Wire(nextLevelButton,    OnNextLevelClicked);   // сверь имя
        Wire(restartButton,      Restart);     // сверь имя
        Wire(menuButton,         OnquitClicked);        // сверь имя
    }

    private static void Wire(Button b, Action action)
    {
        if (b == null)
            return;

        ButtonJuice juice = b.GetComponent<ButtonJuice>();
        if (juice != null)
            juice.SetAction(action);
        else
            Debug.LogWarning("GameManager: на кнопке '" + b.name + "' нет ButtonJuice.");
    }
}