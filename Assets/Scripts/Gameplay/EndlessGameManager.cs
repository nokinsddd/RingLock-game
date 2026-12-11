using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System;

public class EndlessGameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PickController pick;
    [SerializeField] private TapInput tapInput;

    [Header("Ring settings")]
    [SerializeField] private Transform ringCenter;
    [SerializeField] private Transform ringVisual;

    [Header("Zone Prefabs")]
    [SerializeField] private GameObject successZonePrefab;
    [SerializeField] private GameObject badZonePrefab;
    [Tooltip("Дубликат success-префаба с другим цветом (циан/синий). По типу это Success, " +
             "но лежит в отдельном списке и даёт время, а не очки.")]
    [SerializeField] private GameObject bonusZonePrefab;
    [Tooltip("Явный радиус зон. 0 = авто: брать радиус отмычки (Distance центр→pickTip), " +
         "чтобы зоны легли ровно туда, где белая линия. >0 = ручной override в локальных " +
         "единицах ringCenter (обычно = мировым, если scale кольца = 1).")]
    [SerializeField] private float zoneRadius = 0f;

    [Header("Juice")]
    [SerializeField] private Transform pickTip;

    [Header("Level Data (источник сложности волн)")]
    [SerializeField] private LevelDatabase levelDatabase;

    [Header("HUD")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private TMP_Text waveText;

    [Header("HUD Optimization")]
    [SerializeField] private float hudUpdateInterval = 0.1f;
    private float hudTimer;
    private int lastScore = int.MinValue;
    private int lastTimeSeconds = int.MinValue;
    private int lastWave = int.MinValue;
    private int lastComboTenth = int.MinValue;

    [Header("Result Panel (game over)")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultScoreText;
    [SerializeField] private TMP_Text resultBestText;
    [SerializeField] private TMP_Text resultComboText;
    [SerializeField] private TMP_Text resultTimeText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [Tooltip("TMP_Text строки '+N монет' на экране результата. ОБЯЗАТЕЛЬНО назначь в инспекторе,")]
    [SerializeField] private TMP_Text resultCoinsText;
    [Tooltip("Кнопка 'x2 монеты' на экране результата. onClick вешается В ИНСПЕКТОРЕ " +
         "на EndlessGameManager.OnDoubleCoinsClicked (публичный метод), НЕ автоподпиской.")]
    [SerializeField] private Button doubleCoinsButton;
    [SerializeField] private TMP_Text doubleCoinsButtonText;

    [Header("Endless Balance — таймер и штрафы")]
    [Tooltip("Стартовое время забега, сек.")]
    [SerializeField] private float startTime = 30f;
    [Tooltip("Сколько секунд отнимает попадание в плохую зону.")]
    [SerializeField] private float badZoneTimePenalty = 3f;
    [Tooltip("Сколько секунд отнимает промах (тап мимо всех зон). 0 = без штрафа за промах.")]
    [SerializeField] private float missTimePenalty = 1f;

    [Header("Endless Balance — бонусные зоны (время)")]
    [Tooltip("Секунд за обычное попадание в бонусную зону.")]
    [SerializeField] private float bonusRewardNormal = 1.5f;
    [Tooltip("Секунд за идеальное попадание в бонусную зону.")]
    [SerializeField] private float bonusRewardPerfect = 3f;
    [Tooltip("Максимум бонусных зон одновременно на кольце.")]
    [SerializeField] private int maxBonusZones = 1;
    [Tooltip("Раз в сколько секунд спавнится бонусная зона (если есть место и не превышен максимум).")]
    [SerializeField] private float bonusSpawnInterval = 3.5f;
    [Tooltip("Сколько секунд бонусная зона висит, если игрок её не поймал, прежде чем исчезнуть.")]
    [SerializeField] private float bonusZoneLifetime = 7f;

    [Header("Endless Balance — очки и комбо")]
    [SerializeField] private int pointsPerSuccess = 10;
    [SerializeField] private int pointsPerPerfectBase = 15;
    [SerializeField] private float comboStep = 0.1f;
    [SerializeField] private float comboMaxMultiplier = 2.0f;
    [Tooltip("Разворачивать ли отмычку после успешного/бонусного попадания.")]
    [SerializeField] private bool reverseOnSuccess = true;

    [Header("Endless Balance — волны сложности")]
    [Tooltip("Стартовая волна. 30 = изначально высокая сложность (как 30 уровень кампании).")]
    [SerializeField] private int startWave = 30;
    [Tooltip("Секунд на волну. Меньше = быстрее рост. Авторские волны заканчиваются на MaxLevelId, дальше включается процедурное усиление.")]
    [SerializeField] private float waveDurationSeconds = 8f;

    [Header("Spawn")]
    [SerializeField] private int startingSuccessZones = 2;
    [SerializeField] private int startingBadZones = 1;
    [SerializeField] private float minDistanceFromPickDegrees = 20f;
    [SerializeField] private float minZoneGapDegrees = 15f;
    [SerializeField] private int spawnAttempts = 120;
    [SerializeField] private float spawnRetryDelay = 0.2f;
    [SerializeField] private float fallbackRadius = 3f;
    [SerializeField] private float zoneTouchSafetyGap = 0.5f;
    [SerializeField] private float badMaxArcWidthHardCap = 170f;
    [Tooltip("Пауза после тапа в плохую зону перед её новым спавном.")]
    [SerializeField] private float badZoneRespawnDelay = 1.5f;
    [Tooltip("Жизнь НЕпойманной плохой зоны на стартовой волне (сек). Потом линейно до hard.")]
    [SerializeField] private float badZoneLifetimeEasy = 9f;
    [SerializeField] private float badZoneLifetimeHard = 4f;

    [Header("Endless Rewards (очки -> монеты)")]
    [Tooltip("Сколько очков = 1 монета. 10 = каждая 10-я очко даёт монету. Подбери по §1.")]
    [SerializeField] private int pointsPerCoin = 10;

    [Tooltip("Максимум монет за один забег. 0 = без ограничения (чистая линейная зависимость).")]
    [SerializeField] private int maxEndlessCoinsPerRun = 0;

    [Header("Interstitial Ads (endless)")]
    [Tooltip("Минимальный интервал между interstitial, сек. Реклама показывается только после завершения забега.")]
    [SerializeField] private float interstitialMinInterval = 65f;

    [Tooltip("Панель обратного отсчёта перед interstitial. Может быть null.")]
    [SerializeField] private GameObject interstitialCountdownPanel;
    [SerializeField] private TMP_Text interstitialCountdownText;

    [Tooltip("Сколько секунд показывать отсчёт перед запуском interstitial.")]
    [SerializeField] private float interstitialCountdownSeconds = 2f;

    [Tooltip("Доп. пауза после отсчёта перед реальным ShowInterstitialAd.")]
    [SerializeField] private float interstitialDelayAfterResult = 0f;
    
    [Header("Interstitial Input Lock")]
    [Tooltip("CanvasGroup на resultPanel. Если пустой — будет добавлен автоматически.")]
    [SerializeField] private CanvasGroup resultCanvasGroup;

    private bool resultInputLocked;
    private bool resultOriginalBlocksRaycasts = true;

    private Coroutine interstitialRoutine;
    private bool interstitialInProgress;
    private bool rewardedAdInProgress;

    // --- Состояние забега ---
    private enum RunState { Playing, GameOver }
    private RunState state;

    private SaveData save;
    private bool runStarted;
    private bool waitingForSave;
    private float saveWaitTime;

    private int score;
    private int streak;
    private int maxStreak;
    private float elapsed;
    private float timeLeft;
    private int wave;
    private int levelMoveDirection = 1;
    private float bonusTimer;
    private int lastCoinsEarned;

    // --- Параметры текущей волны (из LevelConfig) ---
    private LevelConfig waveConfig;
    private int maxSuccessZones = 2;
    private int maxBadZones = 1;
    private float minSuccessArcWidth = 45f;
    private float maxSuccessArcWidth = 75f;
    private float minBadArcWidth = 25f;
    private float maxBadArcWidth = 45f;
    private float successShrinkSpeed = 8f;
    private float badGrowSpeed = 6f;
    private bool movingEnabled;
    private float moveSpeed;
    private bool invisEnabled;
    private float invisCycle = 5.5f;
    private float invisHidden = 2f;
    private float invisFade = 0.75f;
    private bool perfectEnabled = true;
    private float perfectScale = 0.333f;
    private float perfectMinArc = 0f;
    private float perfectEligibleMin = 0f;
    private float ringRadius;
    private bool coinsDoubled;

    private bool successSpawnScheduled;
    private bool badSpawnScheduled;
    
    public void OnShowEndlessLeaderboardClicked() => LeaderboardService.Instance?.ShowEndlessScore();
    private readonly List<Zone> activeSuccessZones = new List<Zone>();
    private readonly List<Zone> activeBadZones = new List<Zone>();
    private readonly List<Zone> activeBonusZones = new List<Zone>();

    private readonly Queue<Zone> successPool = new Queue<Zone>();
    private readonly Queue<Zone> badPool = new Queue<Zone>();
    private readonly Queue<Zone> bonusPool = new Queue<Zone>();

    // ============================================================
    // Жизненный цикл сцены
    // ============================================================

    private void Awake()
    {
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (interstitialMinInterval <= 0f)
            interstitialMinInterval = 65f;

        if (interstitialCountdownSeconds < 0f)
            interstitialCountdownSeconds = 0f;

        if (interstitialDelayAfterResult < 0f)
            interstitialDelayAfterResult = 0f;

        InterstitialScheduler.MinIntervalSeconds = interstitialMinInterval;

        NormalizeSerializedDefaults();

        if (resultCanvasGroup == null && resultPanel != null)
            resultCanvasGroup = resultPanel.AddComponent<CanvasGroup>();

        if (resultCanvasGroup != null)
            resultOriginalBlocksRaycasts = resultCanvasGroup.blocksRaycasts;
    }

    private void NormalizeSerializedDefaults()
    {
        if (startTime <= 0f) startTime = 30f;
        if (badZoneTimePenalty < 0f) badZoneTimePenalty = 3f;
        if (missTimePenalty < 0f) missTimePenalty = 1f;
        if (bonusRewardNormal <= 0f) bonusRewardNormal = 1.5f;
        if (bonusRewardPerfect <= 0f) bonusRewardPerfect = 3f;
        if (maxBonusZones < 1) maxBonusZones = 1;
        if (bonusSpawnInterval <= 0f) bonusSpawnInterval = 3.5f;
        if (bonusZoneLifetime <= 0f) bonusZoneLifetime = 7f;
        if (comboStep <= 0f) comboStep = 0.1f;
        if (comboMaxMultiplier < 1f) comboMaxMultiplier = 2f;
        if (startWave < 1) startWave = 1;
        if (waveDurationSeconds <= 0f) waveDurationSeconds = 8f;
        if (badZoneRespawnDelay < 0f) badZoneRespawnDelay = 1.5f;
        if (badZoneLifetimeEasy <= 0f) badZoneLifetimeEasy = 9f;
        if (badZoneLifetimeHard <= 0f) badZoneLifetimeHard = 4f;
        if (pointsPerCoin <= 0) pointsPerCoin = 10;
    }

    private float GetStartTimeBonus()
    {
        if (save == null) return 0f;
        return save.startTimeUpgradeLevel * 3f;
    }

    private float GetPerfectBonusMultiplier()
    {
        if (save == null) return 1f;
        return 1f + save.perfectBonusUpgradeLevel * 0.1f;
    }

    private void Start()
    {
        BindJuiceActions();
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (SaveService.IsLoaded)
        {
            BeginRun();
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

            BeginRun();
        }
    }

    private void OnDestroy()
    {
        PlatformBootstrap.GameplayStop();
        MusicManager.Instance?.StopTick();

        CancelInterstitial();

        if (tapInput != null)
            tapInput.OnTap -= HandleTap;

        if (PlatformBootstrap.Instance != null)
        {
            PlatformBootstrap.Instance.OnInitialized -= HandlePlatformInitialized;
            PlatformBootstrap.Instance.OnSavesReady -= HandleSavesReady;
        }
    }

    private void HandlePlatformInitialized(bool success)
    {
        if (TryStartWithSave())
        {
            if (!success)
                Debug.LogWarning("Endless: platform init failed, running with local/default save.");
            return;
        }

        if (PlatformBootstrap.IsSavesReady)
        {
            SaveService.CreateFallbackSave();
            BeginRun();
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

        BeginRun();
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

    private void BeginRun()
    {
        if (runStarted)
            return;

        runStarted = true;
        save = SaveService.Data;

        if (tapInput != null)
            tapInput.OnTap += HandleTap;

        if (resultPanel != null)
            resultPanel.SetActive(false);

        StartRun();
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
                BeginRun();
            }

            return;
        }

        if (state != RunState.Playing)
            return;

        float dt = Time.deltaTime;

        elapsed += dt;
        timeLeft -= dt;

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            GameOver();
            return;
        }

        UpdateBonusSpawner(dt);
        UpdateWave();
        UpdateDynamicZones(dt);

        hudTimer -= dt;
        if (hudTimer <= 0f)
        {
            hudTimer = Mathf.Max(0.02f, hudUpdateInterval);
            UpdateHUD();
        }
    }

    // ============================================================
    // Старт / сброс забега
    // ============================================================

    public void StartRun()
    {
        StopAllCoroutines();
        CancelInterstitial();
        ClearAllZones();

        lastCoinsEarned = 0;
        coinsDoubled = false;

        successSpawnScheduled = false;
        badSpawnScheduled = false;

        state = RunState.Playing;
        PlatformBootstrap.GameplayStart();
        score = 0;
        streak = 0;
        maxStreak = 0;
        elapsed = 0f;
        timeLeft = startTime + GetStartTimeBonus();
        bonusTimer = 0f;
        hudTimer = 0f;
        lastScore = int.MinValue;
        lastTimeSeconds = int.MinValue;
        lastWave = int.MinValue;
        lastComboTenth = int.MinValue;

        ringRadius = ResolveRingRadius();
        levelMoveDirection = UnityEngine.Random.value < 0.5f ? -1 : 1;

        if (pick != null)
        {
            pick.Restore();
            pick.direction = 1;
            pick.SetAngle(0f);
        }

        if (resultPanel != null)
            resultPanel.SetActive(false);

        wave = -1;                 // форсируем ApplyWave на первом UpdateWave
        UpdateWave();
        SpawnInitialZones();
        SpawnBonusZone();          // сразу одна бонус-зона, чтобы игрок понял механику
        UpdateHUD();
        MusicManager.Instance?.PlayGameplay();
    }

    public void OnRestartClicked() => StartRun();

    public void OnMenuClicked() => SceneManager.LoadScene("Menu");

    // ============================================================
    // Волны сложности: авторские волны + процедурное усиление
    // ============================================================

   private void UpdateWave()
    {
        int authoredMaxWave = GetAuthoredMaxWave();
        float step = waveDurationSeconds > 0f ? waveDurationSeconds : 18f;

        int newWave = Mathf.Max(1, startWave) + Mathf.FloorToInt(elapsed / step);
        // After the authored waves the difficulty keeps growing procedurally.
        newWave = Mathf.Clamp(newWave, 1, authoredMaxWave + 30);

        if (newWave != wave)
        {
            wave = newWave;
            ApplyWave(wave);
        }
    }

    private int GetAuthoredMaxWave()
    {
        return (levelDatabase != null && levelDatabase.MaxLevelId > 0)
            ? levelDatabase.MaxLevelId
            : 10;
    }

    private void ApplyWave(int w)
    {
        int authoredMaxWave = GetAuthoredMaxWave();
        int configWave = Mathf.Clamp(w, 1, authoredMaxWave);

        waveConfig = levelDatabase != null
            ? levelDatabase.GetLevel(configWave)
            : LevelConfig.CreateFallback(configWave);

        if (waveConfig == null)
            waveConfig = LevelConfig.CreateFallback(configWave);

        if (pick != null)
            pick.speed = Mathf.Max(10f, waveConfig.pickSpeed);

        maxSuccessZones = Mathf.Max(1, waveConfig.maxSuccessZones);

        bool hasBad = waveConfig.HasMechanic(LevelMechanic.BadZones);
        maxBadZones = hasBad ? Mathf.Max(0, waveConfig.maxBadZones) : 0;

        minSuccessArcWidth = Mathf.Clamp(waveConfig.successMinWidth, 5f, 170f);
        maxSuccessArcWidth = Mathf.Clamp(waveConfig.successMaxWidth, minSuccessArcWidth + 1f, 170f);
        minBadArcWidth = Mathf.Clamp(waveConfig.badMinWidth, 5f, 170f);
        maxBadArcWidth = Mathf.Clamp(waveConfig.badMaxWidth, minBadArcWidth + 1f, 170f);

        successShrinkSpeed = waveConfig.HasMechanic(LevelMechanic.ShrinkingSuccess)
            ? Mathf.Max(0f, waveConfig.successShrinkSpeed) : 0f;
        badGrowSpeed = waveConfig.HasMechanic(LevelMechanic.GrowingBad)
            ? Mathf.Max(0f, waveConfig.badGrowSpeed) : 0f;

        movingEnabled = waveConfig.HasMechanic(LevelMechanic.MovingZones);
        moveSpeed = movingEnabled ? Mathf.Max(0f, waveConfig.movingZoneSpeed) : 0f;

        invisEnabled = waveConfig.HasMechanic(LevelMechanic.BlinkingZones);
        invisCycle  = waveConfig.invisCycle  > 0.3f   ? waveConfig.invisCycle  : 5.5f;
        invisHidden = waveConfig.invisHidden >= 0f    ? waveConfig.invisHidden : 2f;
        invisFade   = waveConfig.invisFade   >= 0.05f ? waveConfig.invisFade   : 0.75f;

        perfectEnabled = waveConfig.enablePerfectZones;
        perfectScale = waveConfig.perfectZoneScale;
        perfectMinArc = waveConfig.perfectMinArcWidth;
        perfectEligibleMin = waveConfig.perfectEligibleMinWidth;

        int beyondAuthored = Mathf.Max(0, w - authoredMaxWave);
        if (beyondAuthored > 0)
            ApplyPostCapScaling(beyondAuthored);

        // Перестраиваем УЖЕ активные зоны (движение/невидимость живут внутри зоны).
        // Бонусные зоны двигаются, но никогда не невидимы (критичны для выживания).
        for (int i = 0; i < activeSuccessZones.Count; i++)
        {
            Zone z = activeSuccessZones[i];
            if (z == null) continue;

            z.SetMoveSettings(movingEnabled, moveSpeed, levelMoveDirection);
        }

        for (int i = 0; i < activeBadZones.Count; i++)
        {
            Zone z = activeBadZones[i];
            if (z == null) continue;

            z.SetMoveSettings(movingEnabled, moveSpeed, levelMoveDirection);
        }

        for (int i = 0; i < activeBonusZones.Count; i++)
        {
            Zone z = activeBonusZones[i];
            if (z == null) continue;

            z.SetMoveSettings(movingEnabled, moveSpeed, levelMoveDirection);
        }
    }

    private void ApplyPostCapScaling(int beyondAuthored)
    {
        beyondAuthored = Mathf.Clamp(beyondAuthored, 1, 30);

        float speedScale = 1f + Mathf.Min(1.5f, beyondAuthored * 0.035f);

        if (pick != null)
            pick.speed = Mathf.Min(240f, pick.speed * speedScale);

        successShrinkSpeed *= speedScale;
        badGrowSpeed *= speedScale;
        moveSpeed *= speedScale;

        minSuccessArcWidth = Mathf.Max(12f, minSuccessArcWidth - beyondAuthored * 0.5f);
        maxSuccessArcWidth = Mathf.Max(minSuccessArcWidth + 1f, maxSuccessArcWidth - beyondAuthored * 0.7f);

        minBadArcWidth = Mathf.Min(150f, minBadArcWidth + beyondAuthored * 0.4f);
        maxBadArcWidth = Mathf.Min(160f, maxBadArcWidth + beyondAuthored * 0.5f);
    }

    // ============================================================
    // Тап: три отдельных списка (bad / bonus / success)
    // ============================================================

    private void HandleTap()
    {
        if (!runStarted || state != RunState.Playing || save == null)
            return;

        // Отмычка в endless не ломается (промах = штраф времени, не кулдаун),
        // поэтому гейта pick.isBroken нет намеренно.

        Zone bad = FindHitZoneInList(activeBadZones);
        if (bad != null) { HitBadZone(bad); return; }

        Zone bonus = FindHitZoneInList(activeBonusZones);
        if (bonus != null) { HitBonusZone(bonus); return; }

        Zone success = FindHitZoneInList(activeSuccessZones);
        if (success != null) { HitSuccessZone(success); return; }

        Miss();
    }

    private Zone FindHitZoneInList(List<Zone> list)
    {
        if (pick == null)
            return null;

        for (int i = 0; i < list.Count; i++)
        {
            Zone zone = list[i];
            if (zone != null && zone.IsHitBy(pick.angle))
                return zone;
        }
        return null;
    }

    private void HitSuccessZone(Zone zone)
    {
        if (zone == null)
            return;

        bool perfect = pick != null && zone.IsPerfectHit(pick.angle);
        int gained = 0;

        if (perfect)
        {
            streak++;

            if (streak > maxStreak)
                maxStreak = streak;

            float multiplier = Mathf.Min(comboMaxMultiplier, 1f + comboStep * (streak - 1));
            multiplier *= GetPerfectBonusMultiplier();

            gained = Mathf.RoundToInt(pointsPerPerfectBase * multiplier);
            score += gained;
        }
        else
        {
            streak = 0;
            gained = pointsPerSuccess;
            score += gained;
        }

        if (reverseOnSuccess && pick != null)
            pick.Reverse();

        JuiceManager.Instance?.PlaySuccess(GetEffectPosition(), perfect, gained);

        RemoveZone(zone, ZoneKind.Success);

        if (state == RunState.Playing)
            SpawnSuccessZone();
    }

    private void HitBonusZone(Zone zone)
    {
        if (zone == null)
            return;

        // Бонус НЕ трогает очковую серию (streak) — серия про precision на success,
        // бонус про выживание. Это разные валюты.
        bool perfect = pick != null && zone.IsPerfectHit(pick.angle);
        float seconds = perfect ? bonusRewardPerfect : bonusRewardNormal;
        timeLeft += seconds;

        if (reverseOnSuccess && pick != null)
            pick.Reverse();

        JuiceManager.Instance?.PlayBonus(GetEffectPosition(), seconds, perfect);

        RemoveZone(zone, ZoneKind.Bonus);

        // Новый бонус появится по таймеру спавнера; сбрасываем таймер,
        // чтобы после пойманного бонуса пауза была полной, а не «до остатка».
        bonusTimer = 0f;
    }

    private void HitBadZone(Zone zone)
    {
        if (zone == null)
            return;

        // Bad больше НЕ конец забега — отнимает время и сбрасывает серию.
        streak = 0;
        timeLeft = Mathf.Max(0f, timeLeft - badZoneTimePenalty);

        JuiceManager.Instance?.PlayBad(GetEffectPosition(), badZoneTimePenalty, false);

        RemoveZone(zone, ZoneKind.Bad);
        StartCoroutine(ScheduleBadZoneRespawn());

        if (timeLeft <= 0f)
            GameOver();
    }

    private void Miss()
    {
        streak = 0;
        timeLeft = Mathf.Max(0f, timeLeft - missTimePenalty);

        JuiceManager.Instance?.PlayMiss(GetEffectPosition(), missTimePenalty);

        if (timeLeft <= 0f)
            GameOver();
    }

    private Vector3 GetEffectPosition()
    {
        if (pickTip != null) return pickTip.position;
        if (pick != null) return pick.transform.position;
        return Vector3.zero;
    }

    // ============================================================
    // Конец забега / рекорд / результат
    // ============================================================

    private void GameOver()
    {
        if (state == RunState.GameOver) return;
        state = RunState.GameOver;
        PlatformBootstrap.GameplayStop();

        MusicManager.Instance?.StopTick();

        int coinsEarned = CalculateEndlessCoins();

        int previousBest = save != null ? save.bestScore : 0;

        bool newBest = save != null && score > 0 && score > previousBest;

        bool isVictory = newBest && previousBest > 0;

        if (isVictory)
            JuiceManager.Instance?.PlayWin(GetEffectPosition());
        else
            JuiceManager.Instance?.PlayLose(GetEffectPosition());

        if (save != null)
        {
            if (coinsEarned > 0)
                save.coins += coinsEarned;

            if (newBest)
                save.bestScore = score;

            if (coinsEarned > 0 || newBest)
                SaveService.Save();
        }

        var lb = LeaderboardService.Instance;
        if (lb != null && save != null && newBest)
            lb.SubmitEndlessScore(save.bestScore);

        lastCoinsEarned = coinsEarned;
        ShowResult(isVictory);

        ScheduleInterstitialCheck();
    }

    private int CalculateEndlessCoins()
    {
        if (score <= 0)
            return 0;

        // Защита на случай, если Normalize не отработал (поле 0 в сериализованных данных).
        int per = pointsPerCoin > 0 ? pointsPerCoin : 10;

        int coins = Mathf.RoundToInt(score / (float)per);

        if (maxEndlessCoinsPerRun > 0 && coins > maxEndlessCoinsPerRun)
            coins = maxEndlessCoinsPerRun;

        return Mathf.Max(0, coins);
    }

    private void ShowResult(bool isVictory = false)
    {
        if (resultPanel != null)
            resultPanel.SetActive(true);
        
        HideInterstitialCountdown();

        if (isVictory)
            MusicManager.Instance?.PlayWin();
        else
            MusicManager.Instance?.PlayLose();

        int best = save != null ? save.bestScore : score;
        float bestMultiplier = maxStreak > 0
            ? Mathf.Min(comboMaxMultiplier, 1f + comboStep * (maxStreak - 1))
            : 1f;
        int survived = Mathf.FloorToInt(elapsed);

        if (resultTitleText != null)
        {
            resultTitleText.text = isVictory
                ? LocalizationService.Get("endless_new_record")
                : LocalizationService.Get("endless_gameover");
        }

        if (resultScoreText != null)
            resultScoreText.text = LocalizationService.Format("endless_score", score);

        if (resultBestText != null)
            resultBestText.text = LocalizationService.Format("endless_best", best);

        if (resultComboText != null)
        {
            string comboLine = LocalizationService.Format("endless_combo", maxStreak);
            resultComboText.text = comboLine + " (x" + bestMultiplier.ToString("0.0") + ")";
        }

        if (resultTimeText != null)
            resultTimeText.text = LocalizationService.Format("endless_survived", survived);

        RefreshEndlessResultButtons();
        
        if (resultCoinsText != null)
        {
            bool showCoins = lastCoinsEarned > 0;
            resultCoinsText.gameObject.SetActive(showCoins);

            if (showCoins)
                resultCoinsText.text = LocalizationService.Format("endless_coins_reward", lastCoinsEarned);
        }

        if (restartButton != null) restartButton.interactable = true;
        if (menuButton != null) menuButton.interactable = true;
    }

    private void RefreshEndlessResultButtons()
    {
        bool adsReady = PlatformBootstrap.IsPlatformReady && PlatformBootstrap.Platform != null;

        if (doubleCoinsButton == null)
            return;

        // Видима, если реклама доступна ИЛИ уже удвоено (чтобы показать «Получено»),
        // как в кампании. При 0 базовых монет удваивать нечего — прячем.
        bool shouldShow = (adsReady || coinsDoubled) && lastCoinsEarned > 0;
        doubleCoinsButton.gameObject.SetActive(shouldShow);

        if (!shouldShow)
            return;

        // Нечего удваивать, если база уже выбила кап (raw >= cap).
        bool capReachedByBase = maxEndlessCoinsPerRun > 0 && lastCoinsEarned >= maxEndlessCoinsPerRun;

        bool interactable = !coinsDoubled && adsReady && !capReachedByBase;
        doubleCoinsButton.interactable = interactable;

        string text = coinsDoubled
            ? LocalizationService.Get("reward_received")
            : LocalizationService.Get("double_reward");

        if (doubleCoinsButtonText != null)
            doubleCoinsButtonText.text = text;
        else
        {
            TMP_Text child = doubleCoinsButton.GetComponentInChildren<TMP_Text>(true);
            if (child != null) child.text = text;
        }
    }

    public void OnDoubleCoinsClicked()
    {
        if (state != RunState.GameOver)
            return;
        if (coinsDoubled)
            return;
        if (lastCoinsEarned <= 0)
            return;

        var platform = PlatformBootstrap.Platform;
        if (platform == null || !PlatformBootstrap.IsPlatformReady)
            return;

        if (doubleCoinsButton != null)
        {
            doubleCoinsButton.interactable = false;
        }

        CancelInterstitial();
        rewardedAdInProgress = true;

        platform.ShowRewardedAd(success =>
        {
            rewardedAdInProgress = false;

            if (!success || coinsDoubled || state != RunState.GameOver || lastCoinsEarned <= 0)
            {
                RefreshEndlessResultButtons();
                return;
            }

            coinsDoubled = true;

            int per = pointsPerCoin > 0 ? pointsPerCoin : 10;
            int raw = Mathf.RoundToInt(score / (float)per);
            int total = maxEndlessCoinsPerRun > 0
                ? Mathf.Min(2 * raw, maxEndlessCoinsPerRun)
                : 2 * raw;
            int bonus = Mathf.Max(0, total - lastCoinsEarned);

            if (save != null && bonus > 0)
            {
                save.coins += bonus;
                SaveService.Save();
            }

            if (resultCoinsText != null)
            {
                int shown = total > 0 ? total : lastCoinsEarned;
                resultCoinsText.gameObject.SetActive(true);
                resultCoinsText.text = LocalizationService.Format("endless_coins_reward", shown);
            }

            RefreshEndlessResultButtons();
        });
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

        if (success)
            Debug.Log("EndlessGameManager: interstitial shown successfully.");
        else
            Debug.Log("EndlessGameManager: interstitial skipped or failed.");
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
            if (state != RunState.GameOver)
            {
                FinishInterstitial(false);
                yield break;
            }

            if (resultPanel == null || !resultPanel.activeSelf)
            {
                FinishInterstitial(false);
                yield break;
            }

            if (rewardedAdInProgress)
            {
                FinishInterstitial(false);
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            UpdateInterstitialCountdownText(duration - elapsed);
            yield return null;
        }

        // ВАЖНО: не скрываем панель после отсчёта.
        SetInterstitialPreparingText();

        if (interstitialDelayAfterResult > 0f)
            yield return new WaitForSecondsRealtime(interstitialDelayAfterResult);

        if (state != RunState.GameOver)
        {
            FinishInterstitial(false);
            yield break;
        }

        if (rewardedAdInProgress)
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
            return;

        interstitialCountdownText.text = LocalizationService.Format("interstitial_countdown", secs);
    }

    // ============================================================
    // Спавн бонусных зон по таймеру
    // ============================================================

    private void UpdateBonusSpawner(float dt)
    {
        bonusTimer += dt;

        if (bonusTimer >= bonusSpawnInterval && activeBonusZones.Count < maxBonusZones)
        {
            bonusTimer = 0f;
            SpawnBonusZone();
        }
    }

    private void SpawnBonusZone()
    {
        if (state != RunState.Playing)
            return;
        if (activeBonusZones.Count >= maxBonusZones)
            return;
        if (bonusZonePrefab == null)
            return;

        if (!TryGetValidZoneAngle(ZoneType.Success, out float angle, out float width))
            return; // нет места — пропустим цикл, спавнер попробует через interval

        Zone zone = GetBonusZoneFromPool();
        if (zone == null)
            return;

        // Бонус по типу Success (работают perfect/движение), но в отдельном списке.
        zone.Configure(ZoneType.Success, angle, ringRadius, width);
        zone.SetPerfectZoneSettings(perfectEnabled, perfectScale, perfectMinArc, perfectEligibleMin);
        zone.SetMoveSettings(movingEnabled, moveSpeed, levelMoveDirection);
        zone.SetInvisibility(false, invisCycle, invisHidden, invisFade); // бонус всегда виден

        activeBonusZones.Add(zone);
        StartCoroutine(BonusZoneLifecycle(zone, bonusZoneLifetime));
    }

    private IEnumerator BonusZoneLifecycle(Zone zone, float lifetime)
    {
        yield return new WaitForSeconds(lifetime);   // scaled: встаёт на паузе PYG

        if (state != RunState.Playing) yield break;
        if (zone == null) yield break;
        if (!activeBonusZones.Contains(zone)) yield break;

        RemoveZone(zone, ZoneKind.Bonus);
        // Респавн не запускаем явно — спавнер создаст новый по bonusSpawnInterval.
    }

    // ============================================================
    // Спавн success / bad (как раньше + респавн bad после тапа)
    // ============================================================

    private void SpawnInitialZones()
    {
        int successToSpawn = Mathf.Clamp(startingSuccessZones, 0, maxSuccessZones);
        int badToSpawn = Mathf.Clamp(startingBadZones, 0, maxBadZones);

        for (int i = 0; i < successToSpawn; i++) SpawnSuccessZone();
        for (int i = 0; i < badToSpawn; i++) SpawnBadZone();
    }

    private void SpawnSuccessZone()
    {
        if (state != RunState.Playing) return;
        if (activeSuccessZones.Count >= maxSuccessZones) return;

        if (!TryGetValidZoneAngle(ZoneType.Success, out float angle, out float width))
        {
            ScheduleSuccessZoneRetry();
            return;
        }

        Zone zone = GetZoneFromPool(ZoneKind.Success);
        if (zone == null) return;

        zone.Configure(ZoneType.Success, angle, ringRadius, width);
        zone.SetPerfectZoneSettings(perfectEnabled, perfectScale, perfectMinArc, perfectEligibleMin);
        zone.SetMoveSettings(movingEnabled, moveSpeed, levelMoveDirection);
        zone.SetInvisibility(invisEnabled, invisCycle, invisHidden, invisFade);

        activeSuccessZones.Add(zone);
    }

    private void SpawnBadZone()
    {
        if (state != RunState.Playing) return;
        if (activeBadZones.Count >= maxBadZones) return;

        if (!TryGetValidZoneAngle(ZoneType.Bad, out float angle, out float width))
        {
            ScheduleBadZoneRetry();
            return;
        }

        Zone zone = GetZoneFromPool(ZoneKind.Bad);
        if (zone == null) return;

        zone.Configure(ZoneType.Bad, angle, ringRadius, width);
        zone.SetMoveSettings(movingEnabled, moveSpeed, levelMoveDirection);
        zone.SetInvisibility(false, invisCycle, invisHidden, invisFade);

        activeBadZones.Add(zone);
        StartCoroutine(BadZoneLifecycle(zone, GetBadZoneLifetime(wave)));
    }

    private float GetBadZoneLifetime(int w)
    {
        int maxWave = (levelDatabase != null && levelDatabase.MaxLevelId > 0)
            ? levelDatabase.MaxLevelId : 50;
        float t = Mathf.Clamp01((w - 1f) / Mathf.Max(1f, maxWave - 1f));
        return Mathf.Lerp(badZoneLifetimeEasy, badZoneLifetimeHard, t);
    }

    private IEnumerator BadZoneLifecycle(Zone zone, float lifetime)
    {
        yield return new WaitForSeconds(lifetime);

        if (state != RunState.Playing) yield break;
        if (zone == null) yield break;
        if (!activeBadZones.Contains(zone)) yield break;

        RemoveZone(zone, ZoneKind.Bad);

        yield return new WaitForSeconds(badZoneRespawnDelay);

        if (state == RunState.Playing && activeBadZones.Count < maxBadZones)
            SpawnBadZone();
    }

    private IEnumerator ScheduleBadZoneRespawn()
    {
        yield return new WaitForSeconds(badZoneRespawnDelay);
        if (state == RunState.Playing && activeBadZones.Count < maxBadZones)
            SpawnBadZone();
    }

    private void ScheduleSuccessZoneRetry()
    {
        if (successSpawnScheduled) return;
        successSpawnScheduled = true;
        StartCoroutine(RetrySpawnSuccessZoneRoutine());
    }
    private void ScheduleBadZoneRetry()
    {
        if (badSpawnScheduled) return;
        badSpawnScheduled = true;
        StartCoroutine(RetrySpawnBadZoneRoutine());
    }
    private IEnumerator RetrySpawnSuccessZoneRoutine()
    {
        yield return new WaitForSeconds(spawnRetryDelay);
        successSpawnScheduled = false;
        if (state == RunState.Playing) SpawnSuccessZone();
    }
    private IEnumerator RetrySpawnBadZoneRoutine()
    {
        yield return new WaitForSeconds(spawnRetryDelay);
        badSpawnScheduled = false;
        if (state == RunState.Playing) SpawnBadZone();
    }

    // ============================================================
    // Пулы / удаление / очистка (три вида зон)
    // ============================================================

    private enum ZoneKind { Success, Bad, Bonus }

    private Zone GetZoneFromPool(ZoneKind kind)
    {
        GameObject prefab = kind == ZoneKind.Bad ? badZonePrefab
                        : kind == ZoneKind.Bonus ? bonusZonePrefab
                        : successZonePrefab;
        Queue<Zone> pool = kind == ZoneKind.Bad ? badPool
                         : kind == ZoneKind.Bonus ? bonusPool
                         : successPool;

        if (prefab == null)
        {
            Debug.LogError("Endless: zone prefab not assigned for " + kind + ".");
            return null;
        }
        if (ringCenter == null)
        {
            Debug.LogError("Endless: ringCenter not assigned.");
            return null;
        }

        Zone zone = null;
        if (pool.Count > 0)
        {
            zone = pool.Dequeue();
            if (zone == null || zone.gameObject == null) zone = null;
        }

        if (zone == null)
        {
            GameObject instance = Instantiate(prefab, ringCenter);
            zone = instance.GetComponent<Zone>();
            if (zone == null) zone = instance.GetComponentInChildren<Zone>(true);
            if (zone == null)
            {
                Debug.LogError("Endless: prefab '" + prefab.name + "' has no Zone.");
                Destroy(instance);
                return null;
            }
        }

        zone.gameObject.SetActive(true);
        zone.transform.SetParent(ringCenter, false);
        zone.transform.localPosition = Vector3.zero;
        zone.transform.localScale = Vector3.one;
        zone.SetBonusVisual(kind == ZoneKind.Bonus);
        return zone;
    }

    private Zone GetBonusZoneFromPool() => GetZoneFromPool(ZoneKind.Bonus);

    private void RemoveZone(Zone zone, ZoneKind kind)
    {
        if (zone == null) return;

        if (kind == ZoneKind.Bad)
        {
            if (activeBadZones.Remove(zone)) DespawnZone(zone, ZoneKind.Bad);
        }
        else if (kind == ZoneKind.Bonus)
        {
            if (activeBonusZones.Remove(zone)) DespawnZone(zone, ZoneKind.Bonus);
        }
        else
        {
            if (activeSuccessZones.Remove(zone)) DespawnZone(zone, ZoneKind.Success);
        }
    }

    private void DespawnZone(Zone zone, ZoneKind kind)
    {
        if (zone == null) return;
        zone.gameObject.SetActive(false);
        if (kind == ZoneKind.Bad) badPool.Enqueue(zone);
        else if (kind == ZoneKind.Bonus) bonusPool.Enqueue(zone);
        else successPool.Enqueue(zone);
    }

    private void ClearAllZones()
    {
        DrainList(activeSuccessZones, ZoneKind.Success);
        DrainList(activeBadZones, ZoneKind.Bad);
        DrainList(activeBonusZones, ZoneKind.Bonus);
    }
    private void DrainList(List<Zone> list, ZoneKind kind)
    {
        while (list.Count > 0)
        {
            Zone z = list[0];
            list.RemoveAt(0);
            DespawnZone(z, kind);
        }
    }

    // ============================================================
    // Валидация углов (учитывает ВСЕ три списка, включая бонусы)
    // ============================================================

    private bool TryGetValidZoneAngle(ZoneType type, out float angle, out float width)
    {
        angle = 0f; width = 0f;
        float minWidth = type == ZoneType.Success ? minSuccessArcWidth : minBadArcWidth;
        float maxWidth = type == ZoneType.Success ? maxSuccessArcWidth : maxBadArcWidth;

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

        if (pick != null && minDistanceFromPickDegrees > 0f)
        {
            float required = halfWidth + minDistanceFromPickDegrees;
            float actual = Mathf.Abs(Mathf.DeltaAngle(candidateAngle, pick.angle));
            if (actual < required) return false;
        }

        if (OverlapsAny(activeSuccessZones, candidateAngle, candidateWidth)) return false;
        if (OverlapsAny(activeBadZones, candidateAngle, candidateWidth)) return false;
        if (OverlapsAny(activeBonusZones, candidateAngle, candidateWidth)) return false; // бонусы тоже не должны пересекаться

        return true;
    }

    private bool OverlapsAny(List<Zone> list, float angle, float width)
    {
        for (int i = 0; i < list.Count; i++)
        {
            Zone z = list[i];
            if (z == null) continue;
            if (ZonesOverlap(angle, width, z.CenterAngle, z.arcWidth, minZoneGapDegrees))
                return true;
        }
        return false;
    }

    private bool ZonesOverlap(float a1, float w1, float a2, float w2, float gap)
    {
        float distance = Mathf.Abs(Mathf.DeltaAngle(a1, a2));
        float required = w1 * 0.5f + w2 * 0.5f + gap;
        return distance < required;
    }

    // ============================================================
    // Динамика зон (success сужается, bad растёт; бонусы статичны по ширине)
    // ============================================================

    private void UpdateDynamicZones(float dt)
    {
        UpdateSuccessZones(dt);
        UpdateBadZones(dt);
        // Бонусные зоны НЕ сужаются и НЕ растут — иначе схлопнутся и станут нечитаемыми.
        // Они только двигаются (SetMoveSettings) и висят по lifetime.
    }

    private void UpdateSuccessZones(float dt)
    {
        for (int i = activeSuccessZones.Count - 1; i >= 0; i--)
        {
            Zone zone = activeSuccessZones[i];
            if (zone == null) { activeSuccessZones.RemoveAt(i); continue; }

            float newWidth = zone.arcWidth - successShrinkSpeed * dt;
            if (newWidth <= 0.5f)
            {
                RemoveZone(zone, ZoneKind.Success);
                if (state == RunState.Playing) SpawnSuccessZone();
                continue;
            }
            zone.SetArcWidth(newWidth);
        }
    }

    private void UpdateBadZones(float dt)
    {
        for (int i = activeBadZones.Count - 1; i >= 0; i--)
        {
            Zone zone = activeBadZones[i];
            if (zone == null) { activeBadZones.RemoveAt(i); continue; }

            float maxWidth = CalculateMaxBadWidth(zone);
            float grown = zone.arcWidth + badGrowSpeed * dt;
            float newWidth = Mathf.Min(grown, maxWidth);
            newWidth = Mathf.Min(newWidth, badMaxArcWidthHardCap);
            if (newWidth < zone.arcWidth) newWidth = zone.arcWidth;
            if (newWidth > 0.01f) zone.SetArcWidth(newWidth);
        }
    }

    private float CalculateMaxBadWidth(Zone badZone)
    {
        if (badZone == null) return 0f;
        float maxWidth = badMaxArcWidthHardCap;

        // Bad не должна влезать в success, другие bad и бонусы.
        maxWidth = Mathf.Min(maxWidth, AllowedAgainst(activeSuccessZones, badZone));
        maxWidth = Mathf.Min(maxWidth, AllowedAgainst(activeBonusZones, badZone));

        for (int i = 0; i < activeBadZones.Count; i++)
        {
            Zone o = activeBadZones[i];
            if (o == null || o == badZone) continue;
            float distance = Mathf.Abs(Mathf.DeltaAngle(badZone.CenterAngle, o.CenterAngle));
            float allowed = 2f * (distance - o.HalfWidth - zoneTouchSafetyGap);
            if (allowed < maxWidth) maxWidth = allowed;
        }
        return Mathf.Max(0f, maxWidth);
    }

    private float AllowedAgainst(List<Zone> others, Zone badZone)
    {
        float maxWidth = badMaxArcWidthHardCap;
        for (int i = 0; i < others.Count; i++)
        {
            Zone z = others[i];
            if (z == null) continue;
            float distance = Mathf.Abs(Mathf.DeltaAngle(badZone.CenterAngle, z.CenterAngle));
            float allowed = 2f * (distance - z.HalfWidth - zoneTouchSafetyGap);
            if (allowed < maxWidth) maxWidth = allowed;
        }
        return maxWidth;
    }

    // ============================================================
    // Радиус / углы / HUD
    // ============================================================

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
        if (value < 0f) value += 360f;
        return value;
    }

    private void UpdateHUD()
    {
        if (scoreText != null && score != lastScore)
        {
            scoreText.text = LocalizationService.Format("endless_score", score);
            lastScore = score;
        }

        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(timeLeft);
            if (seconds != lastTimeSeconds)
            {
                timerText.text = LocalizationService.Format("endless_time", seconds);
                lastTimeSeconds = seconds;
            }
        }

        if (comboText != null)
        {
            if (streak > 1)
            {
                float multiplier = Mathf.Min(comboMaxMultiplier, 1f + comboStep * (streak - 1));
                int tenth = Mathf.RoundToInt(multiplier * 10f);

                if (!comboText.gameObject.activeSelf)
                {
                    comboText.gameObject.SetActive(true);
                }

                if (tenth != lastComboTenth)
                {
                    comboText.text = "x" + (tenth / 10f).ToString("0.0");
                    lastComboTenth = tenth;
                }
            }
            else
            {
                if (comboText.gameObject.activeSelf)
                {
                    comboText.gameObject.SetActive(false);
                }

                lastComboTenth = int.MinValue;
            }
        }

        if (waveText != null && wave != lastWave)
        {
            waveText.text = LocalizationService.Format("endless_wave", wave);
            lastWave = wave;
        }
    }

    private void BindJuiceActions()
    {
        Wire(restartButton, OnRestartClicked);
        Wire(menuButton,    OnMenuClicked);
    }

    private static void Wire(Button b, Action action)
    {
        if (b == null)
            return;

        ButtonJuice juice = b.GetComponent<ButtonJuice>();
        if (juice != null)
            juice.SetAction(action);
        else
            Debug.LogWarning("EndlessGameManager: на кнопке '" + b.name + "' нет ButtonJuice.");
    }
}