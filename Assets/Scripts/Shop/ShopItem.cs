using System;
using UnityEngine;

public enum ShopItemType
{
    Upgrade,
    Cosmetic
}

// Куда именно действует апгрейд. Маппится на поле SaveData в ShopService.
public enum UpgradeEffect
{
    ReducePickCooldown,
    AddStartTime,
    AddLimitedTap,
    AddPerfectBonus
}

// Какой слот косметики заполняет набор.
public enum CosmeticKind
{
    ZoneColors,   // colors[3] = success,bad,perfect
    HitEffects    // prefabs[4] = success,perfect,bad,miss
}

[Serializable]
public class ShopItem
{
    public string id;
    public ShopItemType type;

    [Tooltip("Локализованный ключ названия.")]
    public string titleKey;
    [Tooltip("Локализованный ключ описания.")]
    public string descriptionKey;

    [Tooltip("Иконка (Sprite). Необязательно.")]
    public Sprite icon;

    // --- Upgrade ---
    public UpgradeEffect upgradeEffect;
    [Tooltip("Цены по уровням. Длина = maxLevel. price[i] = стоимость перехода на уровень i+1.")]
    public int[] upgradePrices = new int[0];
    [Tooltip("Максимум уровней (= длина upgradePrices).")]
    public int maxLevel => upgradePrices != null ? upgradePrices.Length : 0;

    // --- Cosmetic ---
    public CosmeticKind cosmeticKind;
[Tooltip("Для ZoneColors: [0]=success, [1]=bad, [2]=perfect, [3]=bonus (опционально). " +
         "Без 4-го цвета бонусные зоны в выживании останутся дефолтного цвета префаба.")]
    public Color[] colors = new Color[0];
    [Tooltip("Для HitEffects: 4 префаба (success,perfect,bad,miss).")]
    public GameObject[] prefabs = new GameObject[0];
    public int price;
}