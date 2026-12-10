using UnityEditor;
using UnityEngine;

public class EndlessWaveGenerator : EditorWindow
{
    private const string DefaultAssetPath = "Assets/Data/EndlessWaves.asset";
    private const string DefaultFolderPath = "Assets/Data";
    private const int WaveCount = 10;

    [MenuItem("Ring Lock/Generate Endless Waves (10)")]
    public static void Open() => GetWindow<EndlessWaveGenerator>("Endless Waves");

    private void OnGUI()
    {
        GUILayout.Label("Генератор волн Endless (10 волн)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Создаёт/перезаписывает ОТДЕЛЬНУЮ базу LevelDatabase из 10 волн для бесконечного режима.\n" +
            "Пишет в ТОТ asset, который назначен в EndlessGameManager активной сцены Endless.\n" +
            "Эта база НЕ связана с кампейн-базой на 50 уровней.",
            MessageType.Info);

        EditorGUILayout.LabelField("Целевой asset:", ResolveTargetPath());
        EditorGUILayout.LabelField("Количество волн:", WaveCount.ToString());
        EditorGUILayout.Space();

        if (GUILayout.Button("Сгенерировать 10 волн Endless", GUILayout.Height(32)))
            Generate();
    }

    private void Generate()
    {
        LevelDatabase db = ResolveTargetDatabase(out string path);
        if (db == null)
        {
            Debug.LogError("Endless waves: не удалось получить/создать LevelDatabase по пути " + path);
            return;
        }

        db.levels.Clear();
        for (int i = 1; i <= WaveCount; i++)
            db.levels.Add(BuildWave(i));

        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = db;
        EditorGUIUtility.PingObject(db);

        Debug.Log("Endless waves: сгенерировано волн = " + db.levels.Count + " -> " + path);
    }

    private LevelDatabase ResolveTargetDatabase(out string path)
    {
        LevelDatabase fromScene = FindAssignedDatabaseInEndlessScenes();
        if (fromScene != null)
        {
            path = AssetDatabase.GetAssetPath(fromScene);
            if (string.IsNullOrEmpty(path))
            {
                path = "<NOT AN ASSET>";
                Debug.LogError("Endless waves: в EndlessGameManager назначен LevelDatabase, который НЕ asset-файл.");
                return null;
            }
            return fromScene;
        }

        EnsureFolder(DefaultFolderPath);
        path = DefaultAssetPath;
        LevelDatabase db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(path);
        if (db == null)
        {
            db = CreateInstance<LevelDatabase>();
            AssetDatabase.CreateAsset(db, path);
        }
        return db;
    }

    private string ResolveTargetPath()
    {
        ResolveTargetDatabase(out string p);
        return p;
    }

    private LevelDatabase FindAssignedDatabaseInEndlessScenes()
    {
        foreach (EndlessGameManager gm in FindAllEndlessManagers())
        {
            if (gm == null) continue;
            var so = new SerializedObject(gm);
            SerializedProperty prop = so.FindProperty("levelDatabase");
            if (prop == null) continue;
            var refObj = prop.objectReferenceValue as LevelDatabase;
            if (refObj != null) return refObj;
        }
        return null;
    }

    private static EndlessGameManager[] FindAllEndlessManagers()
    {
#if UNITY_2023_1_OR_NEWER
        return FindObjectsByType<EndlessGameManager>(FindObjectsSortMode.None);
#else
        return FindObjectsOfType<EndlessGameManager>();
#endif
    }

    private LevelConfig BuildWave(int i)
    {
        float t = Mathf.Clamp01((i - 1) / (float)(WaveCount - 1));

        LevelMechanic m = LevelMechanic.None;
        m |= LevelMechanic.BadZones;
        m |= LevelMechanic.ShrinkingSuccess;
        if (i >= 2) m |= LevelMechanic.MovingZones;
        if (i >= 3) m |= LevelMechanic.GrowingBad;
        if (i >= 4) m |= LevelMechanic.FakeZones;
        if (i >= 5) m |= LevelMechanic.BlinkingZones; // невидимость success

        // Отмычка: волна1 ~78 (быстрее кампейн-1), волна10 ~135.
        float pickSpeed = Mathf.Lerp(78f, 175f, t);

        // Success узкие с самого начала (endless-геометрия с бонусами).
        float successMax = Mathf.Lerp(72f, 42f, t);
        float successMin = Mathf.Lerp(52f, 30f, t);

        // Bad растут по волнам.
        float badMax = Mathf.Lerp(40f, 65f, t);
        float badMin = Mathf.Lerp(29f, 40f, t);

        float shrinkSpeed = Mathf.Lerp(7f, 13f, t);
        float growSpeed   = Mathf.Lerp(5f, 18f, t);
        float moveSpeed   = (m & LevelMechanic.MovingZones) != 0 ? Mathf.Lerp(14f, 30f, t) : 0f;
        float badPenalty  = Mathf.Lerp(1.2f, 2.2f, t); // sane, в endless штраф берётся из полей менеджера

        // Невидимость 
        float invisVisible, invisHidden, invisFade;
        if ((m & LevelMechanic.BlinkingZones) != 0)
        {
            float it = Mathf.Clamp01((i - 5) / (float)(WaveCount - 5)); // 0 на волне 5, 1 на волне 10
            invisFade    = Mathf.Lerp(1.3f, 0.9f, it);
            invisHidden  = Mathf.Lerp(1f, 1.3f, it);
            invisVisible = Mathf.Lerp(2.6f, 1.6f, it);
        }
        else
        {
            invisFade = 0.75f; invisHidden = 0f; invisVisible = 3f;
        }
        float invisCycle = invisVisible + invisHidden + 2f * invisFade;

        // Perfect всегда включён; на поздних волнах чуть уже = сложнее поймать +3 сек.
        float perfectScale = Mathf.Lerp(0.36f, 0.28f, t);

        // Кампейн-поля
        string displayName = "Wave " + i;

        return new LevelConfig
        {
            id = i,
            displayName = displayName,
            chapter = 1,
            nodeType = LevelNodeType.Normal,
            mechanics = m,

            pickSpeed = pickSpeed,

            maxSuccessZones = 2,
            successMinWidth = successMin,
            successMaxWidth = successMax,
            successShrinkSpeed = shrinkSpeed,

            maxBadZones = 2,     
            badMinWidth = badMin,
            badMaxWidth = badMax,
            badGrowSpeed = growSpeed,
            badZoneTimePenalty = badPenalty,

            movingZoneSpeed = moveSpeed,
            limitedTaps = 0,     

            invisCycle = invisCycle,
            invisHidden = invisHidden,
            invisFade = invisFade,

            enablePerfectZones = true,
            perfectZoneScale = perfectScale,
            perfectMinArcWidth = 0f,
            perfectEligibleMinWidth = 0f,

            precisionBonusAngle = 30f,
            precisionBonusTime = 1f,

            baseReward = 0,
            perfectHitRewardPercent = 0f,
            maxPerfectHitRewardPercent = 0f,
            bossRewardMultiplier = 1f
        };
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = System.IO.Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}