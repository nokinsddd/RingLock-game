using UnityEditor;
using UnityEngine;

public class LevelGenerator : EditorWindow
{
    private const string AssetPath = "Assets/Data/LevelDatabase.asset";
    private const string FolderPath = "Assets/Data";

    [MenuItem("Ring Lock/Generate 50 Levels")]
    public static void Open()
    {
        GetWindow<LevelGenerator>("Ring Lock Levels");
    }

    private int totalLevels = 50;

    private void OnGUI()
    {
        GUILayout.Label("Генератор уровней Ring Lock", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Создаёт/перезаписывает LevelDatabase.asset напрямую объектами LevelConfig.\n" +
            "JSON и Newtonsoft не используются.",
            MessageType.Info);

        totalLevels = Mathf.Clamp(EditorGUILayout.IntField("Количество уровней:", totalLevels), 1, 500);

        EditorGUILayout.Space();

        if (GUILayout.Button("Сгенерировать в LevelDatabase.asset", GUILayout.Height(32)))
        {
            Generate();
        }
    }

    private void Generate()
    {
        EnsureFolder(FolderPath);

        LevelDatabase db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(AssetPath);

        if (db == null)
        {
            db = CreateInstance<LevelDatabase>();
            AssetDatabase.CreateAsset(db, AssetPath);
        }

        db.levels.Clear();

        for (int i = 1; i <= totalLevels; i++)
        {
            db.levels.Add(BuildLevel(i));
        }

        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = db;
        EditorGUIUtility.PingObject(db);

        Debug.Log("Ring Lock: сгенерировано уровней = " + db.levels.Count + " -> " + AssetPath);
    }

    private LevelConfig BuildLevel(int i)
    {
        bool isBoss = i % 10 == 0;
        int chapter = (i - 1) / 10 + 1;

        float t = Mathf.Clamp01((i - 1) / Mathf.Max(1f, totalLevels - 1));
        float curve = Mathf.Pow(t, 0.9f);

        // === Единый источник истины для порогов механик ===
        // Меняешь число здесь — меняется и флаг, и (для блинков) знаменатель кривой.
        const int badUnlock   = 3;
        const int shrinkUnlock = 5;
        const int moveUnlock  = 9;   // ← оживляет 10–20
        const int growUnlock  = 13;
        const int fakeUnlock  = 24;  // после 20, чтобы не быть подлым новичкам
        const int limitUnlock = 30;
        const int blinkUnlock = 40;  // позже + мягче = ослабление блинков

        LevelMechanic m = LevelMechanic.None;
        if (i >= badUnlock)    m |= LevelMechanic.BadZones;
        if (i >= shrinkUnlock) m |= LevelMechanic.ShrinkingSuccess;
        if (i >= moveUnlock)   m |= LevelMechanic.MovingZones;
        if (i >= growUnlock)   m |= LevelMechanic.GrowingBad;
        if (i >= fakeUnlock)   m |= LevelMechanic.FakeZones;
        if (i >= limitUnlock)  m |= LevelMechanic.LimitedTaps;
        if (i >= blinkUnlock)  m |= LevelMechanic.BlinkingZones;
        if (isBoss)            m |= LevelMechanic.PrecisionBonus;

        int mechanicCount = CountFlags(m);

        // === Цели и время (вверх по запросу) ===
        int targetSuccess = Mathf.Clamp(3 + i / 3, 3, 18);

        float pickSpeed = Mathf.Lerp(55f, 170f, curve);
        float duration  = Mathf.Lerp(40f, 28f, t);
        if (isBoss) duration += 6f;

        // === Ширины зон ===
        float successMax = Mathf.Lerp(95f, 50f, t);
        float successMin = Mathf.Lerp(70f, 26f, t);
        float badMax     = Mathf.Lerp(35f, 70f, t);
        float badMin     = Mathf.Lerp(18f, 30f, t);

        // === Скорости механик (потолки снижены — раз целей/времени больше) ===
        float shrinkSpeed = (m & LevelMechanic.ShrinkingSuccess) != 0 ? Mathf.Lerp(3f, 10f, t) : 0f;
        float growSpeed   = (m & LevelMechanic.GrowingBad)       != 0 ? Mathf.Lerp(3f, 9f, t)  : 0f;
        float moveSpeed   = (m & LevelMechanic.MovingZones)      != 0 ? Mathf.Lerp(9f, 26f, t) : 0f;
        float badPenalty  = Mathf.Lerp(1f, 1.8f, t);

        int maxBad = isBoss ? 2 : (((m & LevelMechanic.BadZones) != 0) ? 1 : 0);

        int limitedTaps = 0;
        if ((m & LevelMechanic.LimitedTaps) != 0)
        {
            int margin = i < 40 ? 4 : 3;   // щедрее, раз механик много
            limitedTaps = targetSuccess + margin;
        }


        // === Временная невидимость success-зон: трапеция с плато ===
        // fade   = длительность исчезновения И появления (симметрично), сек.
        // hidden = сколько секунд зона лежит полностью невидимой, сек.
        // visible= пауза полной видимости между исчезновениями, сек.
        // cycle  = visible + hidden + 2*fade.
        float invisVisible, invisHidden, invisFade;

        if ((m & LevelMechanic.BlinkingZones) != 0)
        {
            float invisSpan = Mathf.Max(1f, totalLevels - blinkUnlock);
            float invisT = Mathf.Clamp01((i - blinkUnlock) / invisSpan);

            // Исчезновение/появление: 1.0 с (мягко, 40) -> 0.5 с (резче, 50). Ровно в ТЗ.
            invisFade = Mathf.Lerp(1.0f, 0.5f, invisT);

            // Плато невидимости: 1.5 с (40) -> 2.5 с (50). Ровно в ТЗ.
            invisHidden = Mathf.Lerp(1f, 1.8f, invisT);

            // Пауза видимости: 3.0 с (40, реже моргает) -> 1.8 с (50, чаще).
            invisVisible = Mathf.Lerp(3.0f, 2f, invisT);

            // Боссы и так со всеми механиками + precision — невидимость мягче.
            if (isBoss)
            {
                invisFade    = Mathf.Lerp(invisFade,    1.0f, 0.6f);
                invisHidden  = Mathf.Lerp(invisHidden,  1.5f, 0.6f);
                invisVisible = Mathf.Lerp(invisVisible, 4.0f, 0.6f);
            }
        }
        else
        {
            // Уровни без флага: значения не применяются (enabled=false), но держим sane.
            invisFade    = 0.75f;
            invisHidden  = 0f;
            invisVisible = 3f;
        }

        float invisCycle = invisVisible + invisHidden + 2f * invisFade;

        // === Награда (зависит и от длины уровня) ===
        int baseReward = Mathf.RoundToInt(8f + i * 1.4f + mechanicCount * 1.5f + targetSuccess * 0.4f);
        float perfectPct = Mathf.Lerp(10f, 22f, t);
        float perfectMax = Mathf.Lerp(30f, 70f, t);

        // Тернарники ВНЕ интерполяций — CS8361 невозможен.
        string displayName = isBoss ? ("BOSS " + i) : ("Level " + i);
        LevelNodeType nodeType = isBoss ? LevelNodeType.Boss : LevelNodeType.Normal;
        float bossMult = isBoss ? Mathf.Lerp(1.3f, 1.8f, t) : 1f;

        return new LevelConfig
        {
            id = i,
            displayName = displayName,
            chapter = chapter,
            nodeType = nodeType,
            mechanics = m,

            targetSuccess = targetSuccess,
            duration = duration,
            pickSpeed = pickSpeed,

            maxSuccessZones = 2,
            successMinWidth = successMin,
            successMaxWidth = successMax,
            successShrinkSpeed = shrinkSpeed,

            maxBadZones = maxBad,
            badMinWidth = badMin,
            badMaxWidth = badMax,
            badGrowSpeed = growSpeed,
            badZoneTimePenalty = badPenalty,

            movingZoneSpeed = moveSpeed,
            limitedTaps = limitedTaps,

            invisCycle = invisCycle,
            invisHidden = invisHidden,
            invisFade = invisFade,

            enablePerfectZones = true,
            perfectZoneScale = 0.333f,

            precisionBonusAngle = 30f,
            precisionBonusTime = 1f,

            baseReward = baseReward,
            perfectHitRewardPercent = perfectPct,
            maxPerfectHitRewardPercent = perfectMax,
            bossRewardMultiplier = bossMult
        };
    }

    private static int CountFlags(LevelMechanic m)
    {
        int count = 0;
        for (int bit = 0; bit < 16; bit++)
        {
            LevelMechanic mask = (LevelMechanic)(1 << bit);
            if ((m & mask) != 0) count++;
        }
        return count;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = System.IO.Path.GetFileName(folder);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, name);
    }
}