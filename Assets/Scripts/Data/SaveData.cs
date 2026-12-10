using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version = 1;
    public long updatedAt;
    public string language = ""; // "" = авто (платформа/система); "ru"/"en" = ручной выбор

    public int coins;

    [Tooltip("Самый открытый уровень. Фактически highest unlocked level.")]
    public int currentLevel = 1;

    [Tooltip("Уровень, выбранный игроком для запуска.")]
    public int selectedLevel = 1;

    [Tooltip("Звёзды по уровням. Индекс = id уровня. Значение = 0..3.")]
    public List<int> levelStars = new List<int>();

    // --- Shop: апгрейды (0..2) ---
    public int startTimeUpgradeLevel = 0;
    public int extraTapUpgradeLevel = 0;
    public int perfectBonusUpgradeLevel = 0;
    // cooldownUpgradeLevel уже существует — не дублируй.

    // --- Shop: косметика (id купленных / экипированного) ---
    public List<string> ownedZoneColors = new List<string>();
    public List<string> ownedHitEffects = new List<string>();
    public string equippedZoneColors = "";
    public string equippedHitEffects = "";

    public int bestScore;
    // в SaveData:
    public int bestCoinsEver = 0;

    public int cooldownUpgradeLevel;

    public bool tutorialCompleted;
    public bool musicEnabled = true;
    public bool sfxEnabled = true;

    public float GetPickCooldownSeconds()
    {
        switch (cooldownUpgradeLevel)
        {
            case 1:
                return 1.5f;
            case 2:
                return 1.0f;
            default:
                return 2.0f;
        }
    }
}