using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class ProjectValidator : IPreprocessBuildWithReport
{
    private const string LevelDatabasePath = "Assets/Data/LevelDatabase.asset";
    private const string EndlessWavesPath = "Assets/Data/EndlessWaves.asset";
    private const string SettingsPath = "Assets/PluginYourGames/Resources/SettingsYG2.asset";
    private const string MenuScenePath = "Assets/Scenes/Menu.unity";

    private static int lastErrorCount;

    public int callbackOrder => 0;

    [MenuItem("Ring Lock/Validate Project")]
    public static void ValidateFromMenu()
    {
        Validate(true);
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        Validate(false);

        if (lastErrorCount > 0)
            throw new BuildFailedException($"RingLock validation failed with {lastErrorCount} error(s). See Console.");
    }

    private static void Validate(bool verbose)
    {
        int errors = 0;
        int warnings = 0;

        ValidateLevelDatabase(LevelDatabasePath, "campaign", ref errors, ref warnings);
        ValidateLevelDatabase(EndlessWavesPath, "endless", ref errors, ref warnings);
        ValidateLocalization(ref errors, ref warnings);
        ValidatePyGSettings(ref errors, ref warnings);
        ValidateLeaderboardScene(ref errors, ref warnings);
        ValidateBuildScenes(ref errors, ref warnings);

        lastErrorCount = errors;

        if (verbose || errors > 0 || warnings > 0)
        {
            string summary = $"RingLock validation: errors={errors}, warnings={warnings}.";
            if (errors > 0)
                Debug.LogError(summary);
            else if (warnings > 0)
                Debug.LogWarning(summary);
            else
                Debug.Log(summary);
        }
    }

    private static void ValidateLevelDatabase(
        string path,
        string label,
        ref int errors,
        ref int warnings)
    {
        LevelDatabase db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(path);
        if (db == null)
        {
            Debug.LogError($"[{label}] Не найден LevelDatabase: {path}");
            errors++;
            return;
        }

        if (db.levels == null || db.levels.Count == 0)
        {
            Debug.LogError($"[{label}] База уровней пустая: {path}");
            errors++;
            return;
        }

        HashSet<int> ids = new HashSet<int>();

        for (int i = 0; i < db.levels.Count; i++)
        {
            LevelConfig level = db.levels[i];
            if (level == null)
            {
                Debug.LogError($"[{label}] Null level at index {i} in {path}");
                errors++;
                continue;
            }

            if (!ids.Add(level.id))
            {
                Debug.LogError($"[{label}] Дублирующийся id={level.id} в {path}");
                errors++;
            }

            if (level.targetSuccess < 1)
            {
                Debug.LogError($"[{label}] id={level.id}: targetSuccess < 1");
                errors++;
            }

            if (level.duration < 5f)
            {
                Debug.LogError($"[{label}] id={level.id}: duration < 5 sec");
                errors++;
            }

            if (level.successMinWidth > level.successMaxWidth)
            {
                Debug.LogError($"[{label}] id={level.id}: successMinWidth > successMaxWidth");
                errors++;
            }

            if (level.badMinWidth > level.badMaxWidth)
            {
                Debug.LogError($"[{label}] id={level.id}: badMinWidth > badMaxWidth");
                errors++;
            }

            if (level.successMaxWidth > 180f || level.badMaxWidth > 180f)
            {
                Debug.LogWarning($"[{label}] id={level.id}: слишком широкая зона (>180°)");
                warnings++;
            }

            if (level.nodeType == LevelNodeType.Boss && level.mechanics.HasFlag(LevelMechanic.PrecisionBonus))
            {
                Debug.LogWarning($"[{label}] id={level.id}: PrecisionBonus помечен, но механика не реализована.");
                warnings++;
            }
        }
    }

    private static void ValidateLocalization(ref int errors, ref int warnings)
    {
        string[] files;
        try
        {
            files = Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories);
        }
        catch (Exception e)
        {
            Debug.LogError("Localization validation: cannot read Assets/Scripts: " + e.Message);
            errors++;
            return;
        }

        Regex usage = new Regex(
            "LocalizationService\\.(?:Get|Format)\\(\\s*\"([^\"]+)\"",
            RegexOptions.Compiled);

        HashSet<string> keys = new HashSet<string>();

        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            MatchCollection matches = usage.Matches(text);
            for (int i = 0; i < matches.Count; i++)
                keys.Add(matches[i].Groups[1].Value);
        }

        string[] required =
        {
            "language_label",
            "revive",
            "platform_offline",
            "game_loading",
            "save_load_error",
            "tutorial_title",
            "tutorial_body",
            "tutorial_ok"
        };

        for (int i = 0; i < required.Length; i++)
            keys.Add(required[i]);

        foreach (string key in keys)
        {
            if (!LocalizationService.HasKey(key, "ru"))
            {
                Debug.LogError($"Localization: missing ru key '{key}'");
                errors++;
            }

            if (!LocalizationService.HasKey(key, "en"))
            {
                Debug.LogError($"Localization: missing en key '{key}'");
                errors++;
            }
        }

        if (keys.Count == 0)
        {
            Debug.LogWarning("Localization validation: no keys found in scripts.");
            warnings++;
        }
    }

    private static void ValidatePyGSettings(ref int errors, ref int warnings)
    {
        string versionPath = "Assets/PluginYourGames/Version.txt";
        if (File.Exists(versionPath))
        {
            string version = File.ReadAllText(versionPath).Trim();
            if (!version.StartsWith("v2.01") && !version.StartsWith("v2.02"))
            {
                Debug.LogWarning($"PYG version is {version}; expected 2.01+.");
                warnings++;
            }
        }
        else
        {
            Debug.LogError("PYG version file not found.");
            errors++;
        }

        YG.InfoYG settings = AssetDatabase.LoadAssetAtPath<YG.InfoYG>(SettingsPath);
        if (settings == null)
        {
            Debug.LogError($"PYG settings not found: {SettingsPath}");
            errors++;
            return;
        }

        if (settings.Basic.autoGRA)
        {
            Debug.LogError("PYG: autoGRA must be disabled; Game Ready is sent manually by PlatformBootstrap.");
            errors++;
        }

        if (!settings.Storage.saveCloud)
        {
            Debug.LogError("PYG: saveCloud must be enabled for Yandex Games.");
            errors++;
        }

        if (settings.Storage.saveLocal)
        {
            Debug.LogWarning("PYG: saveLocal is enabled. For Yandex Games cloud-only is expected.");
            warnings++;
        }

        if (settings.Storage.flush)
        {
            Debug.LogWarning("PYG: flush is enabled; queued saves are recommended.");
            warnings++;
        }

        if (settings.InterstitialAdv.interAdvInterval < 60)
        {
            Debug.LogWarning("PYG: interstitial interval is below 60 seconds.");
            warnings++;
        }

        if (!settings.Leaderboards.enable)
        {
            Debug.LogError("PYG: leaderboards are disabled.");
            errors++;
        }

        bool hasEndless = false;
        bool hasCoins = false;

        if (settings.Leaderboards.listLBSim != null)
        {
            for (int i = 0; i < settings.Leaderboards.listLBSim.Length; i++)
            {
                string name = settings.Leaderboards.listLBSim[i]?.technoName;
                if (name == "endless_score") hasEndless = true;
                if (name == "coins") hasCoins = true;
            }
        }

        if (!hasEndless)
        {
            Debug.LogError("PYG: leaderboard 'endless_score' is not configured.");
            errors++;
        }

        if (!hasCoins)
        {
            Debug.LogError("PYG: leaderboard 'coins' is not configured.");
            errors++;
        }
    }

    private static void ValidateLeaderboardScene(ref int errors, ref int warnings)
    {
        if (!File.Exists(MenuScenePath))
        {
            Debug.LogError("Menu scene not found.");
            errors++;
            return;
        }

        string scene = File.ReadAllText(MenuScenePath);
        Match match = Regex.Match(scene, @"endlessScoreId:\s*(\S+)");
        if (!match.Success)
        {
            Debug.LogWarning("LeaderboardService: endlessScoreId not found in Menu scene.");
            warnings++;
            return;
        }

        string id = match.Groups[1].Value.Trim();
        if (id != "endless_score")
        {
            Debug.LogError($"LeaderboardService: endlessScoreId='{id}', expected 'endless_score'.");
            errors++;
        }

        Match coinsMatch = Regex.Match(scene, @"coinsScoreId:\s*(\S+)");
        if (!coinsMatch.Success)
        {
            Debug.LogWarning("LeaderboardService: coinsScoreId not found in Menu scene.");
            warnings++;
        }
        else
        {
            string coinsId = coinsMatch.Groups[1].Value.Trim();
            if (coinsId != "coins")
            {
                Debug.LogError($"LeaderboardService: coinsScoreId='{coinsId}', expected 'coins'.");
                errors++;
            }
        }
    }

    private static void ValidateBuildScenes(ref int errors, ref int warnings)
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes == null || scenes.Length == 0)
        {
            Debug.LogError("Build Settings: no scenes.");
            errors++;
            return;
        }

        string[] required =
        {
            "Assets/Scenes/Menu.unity",
            "Assets/Scenes/Game.unity",
            "Assets/Scenes/Endless.unity"
        };

        for (int i = 0; i < required.Length; i++)
        {
            bool found = false;
            for (int j = 0; j < scenes.Length; j++)
            {
                if (scenes[j].enabled && scenes[j].path == required[i])
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                Debug.LogError("Build Settings: missing enabled scene " + required[i]);
                errors++;
            }
        }
    }
}
