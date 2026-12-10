using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopDatabase", menuName = "Ring Lock/Shop Database")]
public class ShopDatabase : ScriptableObject
{
    public List<ShopItem> items = new List<ShopItem>();

    public ShopItem Find(string id)
    {
        if (items == null || string.IsNullOrEmpty(id))
            return null;
        return items.Find(x => x != null && x.id == id);
    }

    public List<ShopItem> GetUpgrades()
    {
        var list = new List<ShopItem>();
        if (items == null) return list;
        for (int i = 0; i < items.Count; i++)
            if (items[i] != null && items[i].type == ShopItemType.Upgrade)
                list.Add(items[i]);
        return list;
    }

    public List<ShopItem> GetCosmetics(CosmeticKind kind)
    {
        var list = new List<ShopItem>();
        if (items == null) return list;
        for (int i = 0; i < items.Count; i++)
        {
            ShopItem it = items[i];
            if (it != null && it.type == ShopItemType.Cosmetic && it.cosmeticKind == kind)
                list.Add(it);
        }
        return list;
    }
}