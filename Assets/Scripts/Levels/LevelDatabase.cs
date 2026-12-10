using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "LevelDatabase", menuName = "Ring Lock/Level Database")]
public class LevelDatabase : ScriptableObject
{
    [Tooltip("Список уровней. id должен быть уникальным.")]
    public List<LevelConfig> levels = new List<LevelConfig>();

    // Последний реальный уровень кампании = максимальный id в списке.
    // 0 = база пустая (тогда вызывающий код сам решает фолбэк).
    public int MaxLevelId
    {
        get
        {
            if (levels == null || levels.Count == 0)
                return 0;

            int max = 0;

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] != null && levels[i].id > max)
                    max = levels[i].id;
            }

            return max;
        }
    }

    public LevelConfig GetLevel(int levelId)
    {
        if (levels == null || levels.Count == 0)
        {
            Debug.LogWarning(
                "LevelDatabase: список уровней пуст. Fallback id=" + levelId + ". " +
                "Проверь, что LevelDatabase.asset сгенерирован и назначен.");
            return LevelConfig.CreateFallback(levelId);
        }

        LevelConfig config = levels.Find(x => x.id == levelId);

        if (config == null)
        {
            Debug.LogWarning(
                "LevelDatabase: уровень id=" + levelId + " не найден (записей: " +
                levels.Count + ", max id=" + MaxLevelId + "). Fallback.");
            return LevelConfig.CreateFallback(levelId);
        }

        return config;
    }

    public bool HasLevel(int levelId)
    {
        if (levels == null || levels.Count == 0)
            return false;

        return levels.Exists(x => x.id == levelId);
    }
}