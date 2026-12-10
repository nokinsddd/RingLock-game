using System;
using UnityEngine;

public static class ShopService
{
    // Устанавливается из MenuManager.PrepareMenuAndShow (и дублируется в ShopManager.Awake).
    public static ShopDatabase Database { get; private set; }

    public static void SetDatabase(ShopDatabase db)
    {
        Database = db;
    }

    public static event Action OnPurchased;        // монеты/статусы изменились
    public static event Action OnEquippedChanged;  // активный набор сменился (для JuiceManager)

    public static bool CanAfford(int price)
    {
        if (!SaveService.IsLoaded || SaveService.Data == null)
            return false;
        return SaveService.Data.coins >= price;
    }

    // Единая точка «нажать кнопку карточки». Возвращает true, если что-то произошло.
    public static bool BuyOrEquip(ShopItem item)
    {
        if (item == null || !SaveService.IsLoaded || SaveService.Data == null)
            return false;

        var save = SaveService.Data;

        if (item.type == ShopItemType.Upgrade)
            return BuyUpgrade(item, save);

        return BuyOrToggleCosmetic(item, save);
    }

    private static bool BuyUpgrade(ShopItem item, SaveData save)
    {
        int current = GetUpgradeLevel(item.upgradeEffect, save);
        if (current >= item.maxLevel)
            return false; // уже максимум

        int price = item.upgradePrices[current]; // стоимость следующего уровня
        if (save.coins < price)
            return false;

        save.coins -= price;
        SetUpgradeLevel(item.upgradeEffect, save, current + 1);
        SaveService.Save();
        OnPurchased?.Invoke();
        return true;
    }

    private static bool BuyOrToggleCosmetic(ShopItem item, SaveData save)
    {
        bool owned = IsOwned(item, save);

        if (!owned)
        {
            if (save.coins < item.price)
                return false;
            save.coins -= item.price;
            MarkOwned(item, save, true);
            SaveService.Save();
            OnPurchased?.Invoke();
            return true;
        }

        // Уже куплено -> переключаем экипировку.
        ToggleEquip(item, save);
        SaveService.Save();
        OnEquippedChanged?.Invoke();
        return true;
    }

    // --- маппинг апгрейдов на поля SaveData ---
    private static int GetUpgradeLevel(UpgradeEffect e, SaveData s)
    {
        switch (e)
        {
            case UpgradeEffect.ReducePickCooldown: return s.cooldownUpgradeLevel;
            case UpgradeEffect.AddStartTime:       return s.startTimeUpgradeLevel;
            case UpgradeEffect.AddLimitedTap:      return s.extraTapUpgradeLevel;
            case UpgradeEffect.AddPerfectBonus:    return s.perfectBonusUpgradeLevel;
            default: return 0;
        }
    }

    private static void SetUpgradeLevel(UpgradeEffect e, SaveData s, int v)
    {
        switch (e)
        {
            case UpgradeEffect.ReducePickCooldown: s.cooldownUpgradeLevel = v; break;
            case UpgradeEffect.AddStartTime:       s.startTimeUpgradeLevel = v; break;
            case UpgradeEffect.AddLimitedTap:      s.extraTapUpgradeLevel = v; break;
            case UpgradeEffect.AddPerfectBonus:    s.perfectBonusUpgradeLevel = v; break;
        }
    }

    // --- косметика: owned / equipped ---
    public static bool IsOwned(ShopItem item, SaveData s)
    {
        if (item == null || s == null) return false;
        var list = item.cosmeticKind == CosmeticKind.ZoneColors ? s.ownedZoneColors : s.ownedHitEffects;
        return list != null && list.Contains(item.id);
    }

    private static void MarkOwned(ShopItem item, SaveData s, bool v)
    {
        var list = item.cosmeticKind == CosmeticKind.ZoneColors ? s.ownedZoneColors : s.ownedHitEffects;
        if (list == null)
        {
            list = new System.Collections.Generic.List<string>();
            if (item.cosmeticKind == CosmeticKind.ZoneColors) s.ownedZoneColors = list;
            else s.ownedHitEffects = list;
        }
        if (v && !list.Contains(item.id)) list.Add(item.id);
    }

    private static void ToggleEquip(ShopItem item, SaveData s)
    {
        if (item.cosmeticKind == CosmeticKind.ZoneColors)
            s.equippedZoneColors = (s.equippedZoneColors == item.id) ? "" : item.id;
        else
            s.equippedHitEffects = (s.equippedHitEffects == item.id) ? "" : item.id;
    }

    public static bool IsEquipped(ShopItem item, SaveData s)
    {
        if (item == null || s == null) return false;
        return item.cosmeticKind == CosmeticKind.ZoneColors
            ? s.equippedZoneColors == item.id
            : s.equippedHitEffects == item.id;
    }

    // --- отдача активных данных для Zone / JuiceManager (null = дефолт) ---
    public static Color[] GetCurrentZoneColors()
    {
        if (Database == null || !SaveService.IsLoaded || SaveService.Data == null)
            return null;
        string id = SaveService.Data.equippedZoneColors;
        if (string.IsNullOrEmpty(id)) return null;
        ShopItem it = Database.Find(id);
        if (it == null || it.colors == null || it.colors.Length < 3) return null;
        return it.colors; // [0]=success, [1]=bad, [2]=perfect, [3]=bonus
    }

    public static GameObject[] GetCurrentHitEffectPrefabs()
    {
        if (Database == null || !SaveService.IsLoaded || SaveService.Data == null)
            return null;
        string id = SaveService.Data.equippedHitEffects;
        if (string.IsNullOrEmpty(id)) return null;
        ShopItem it = Database.Find(id);
        if (it == null || it.prefabs == null || it.prefabs.Length < 4) return null;
        return it.prefabs; // [0]=success,[1]=perfect,[2]=bad,[3]=miss
    }
}