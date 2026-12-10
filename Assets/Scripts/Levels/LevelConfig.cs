using UnityEngine;

[System.Serializable]
public class LevelConfig
{
    [Header("Identity")]
    public int id = 1;
    public string displayName = "Level 1";
    public int chapter = 1;
    public LevelNodeType nodeType = LevelNodeType.Normal;

    [Header("Mechanics")]
    public LevelMechanic mechanics = LevelMechanic.None;

    [Header("Objective")]
    public int targetSuccess = 3;
    public float duration = 30f;

    [Header("Pick")]
    public float pickSpeed = 75f;

    [Header("Success Zones")]
    public int maxSuccessZones = 2;
    public float successMinWidth = 25f;
    public float successMaxWidth = 80f;
    public float successShrinkSpeed = 8f;

    [Header("Perfect Zones")]
    public bool enablePerfectZones = true;

    [Tooltip("Насколько идеальная зона меньше обычной. 0.333 = в 3 раза меньше.")]
    [Range(0.1f, 0.9f)]
    public float perfectZoneScale = 0.333f;

    [Tooltip("Минимальная ширина идеальной зоны в градусах. 0 = строго пропорционально.")]
    public float perfectMinArcWidth = 0f;

    [Tooltip("Если успешная зона уже этого значения, Perfect не засчитывается. 0 = выключено.")]
    public float perfectEligibleMinWidth = 0f;

    [Header("Bad Zones")]
    public int maxBadZones = 1;
    public float badMinWidth = 20f;
    public float badMaxWidth = 70f;
    public float badGrowSpeed = 6f;
    public float badZoneTimePenalty = 1.5f;

    [Header("Moving Zones")]
    public float movingZoneSpeed = 15f;

    [Header("Invisibility Zones")]
    [Tooltip("Полный цикл «видна → исчезла → появилась» в секундах.")]
    [Range(0.5f, 12f)]
    public float invisCycle = 5.5f;

    [Tooltip("Сколько секунд зона лежит полностью невидимой (плато нуля).")]
    [Range(0f, 6f)]
    public float invisHidden = 2f;

    [Tooltip("Длительность плавного исчезновения и появления, сек (симметрично).")]
    [Range(0.05f, 2f)]
    public float invisFade = 0.75f;

    [Header("Limited Taps")]
    public int limitedTaps = 0;

    [Header("Precision Bonus")]
    public float precisionBonusAngle = 35f;
    public float precisionBonusTime = 1f;

    [Header("Reward")]
    public int baseReward = 10;

    [Tooltip("Сколько процентов даёт каждое Perfect-попадание.")]
    public float perfectHitRewardPercent = 15f;

    [Tooltip("Максимальный бонус от Perfect-попаданий в процентах.")]
    public float maxPerfectHitRewardPercent = 60f;

    [Tooltip("Множитель награды для босс-уровней.")]
    public float bossRewardMultiplier = 1.5f;

    public bool HasMechanic(LevelMechanic mechanic)
    {
        return (mechanics & mechanic) != 0;
    }

    public static LevelConfig CreateFallback(int levelId)
    {
        return new LevelConfig
        {
            id = levelId,
            displayName = $"Level {levelId}",
            chapter = 1,
            nodeType = LevelNodeType.Normal,
            mechanics = LevelMechanic.None,
            targetSuccess = 3,
            duration = 30f,
            pickSpeed = 75f,
            maxSuccessZones = 2,
            successMinWidth = 25f,
            successMaxWidth = 80f,
            successShrinkSpeed = 8f,
            maxBadZones = 0,
            badMinWidth = 20f,
            badMaxWidth = 60f,
            badGrowSpeed = 0f,
            badZoneTimePenalty = 1.5f,
            movingZoneSpeed = 15f,
            limitedTaps = 0,
            precisionBonusAngle = 35f,
            precisionBonusTime = 1f,
        };
    }
}