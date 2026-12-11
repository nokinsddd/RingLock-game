using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [SerializeField] private ShopDatabase database;

    [Header("Tabs")]
    [SerializeField] private Button upgradesTab;
    [SerializeField] private Button colorsTab;
    [SerializeField] private Button effectsTab;
    [SerializeField] private TMP_Text upgradesTabText;
    [SerializeField] private TMP_Text colorsTabText;
    [SerializeField] private TMP_Text effectsTabText;
    [SerializeField] private TMP_Text shopTitle;

    [Header("List")]
    [SerializeField] private Transform content;
    [SerializeField] private ShopItemView itemPrefab;

    [Header("Header")]
    [SerializeField] private TMP_Text coinsText;

    private enum Tab { Upgrades, Colors, Effects }
    private Tab activeTab = Tab.Upgrades;

    private readonly List<ShopItemView> spawned = new List<ShopItemView>();

    // Исходные цвета фона вкладок, чтобы подсветка не зависела от white/медного
    // и не требовала SerializeField-полей (ловушка field-init).
    private Color[] originalTabImageColors;

    private void Awake()
    {
        if (database != null)
            ShopService.SetDatabase(database); // идемпотентно; MenuManager тоже сетит

        CacheOriginalTabColors();
    }

    private void OnEnable()
    {
        ShopService.OnPurchased += HandleChanged;
        ShopService.OnEquippedChanged += HandleChanged;

        
        ApplyShopTitle();

        RefreshTabs();
        Refresh();
    }

    private void OnDisable()
    {
        ShopService.OnPurchased -= HandleChanged;
        ShopService.OnEquippedChanged -= HandleChanged;
    }

    private void HandleChanged()
    {
        UpdateCoins();
        RefreshExistingItems();
    }

    private void RefreshExistingItems()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] != null)
                spawned[i].Refresh();
        }
    }

    // === ПУБЛИЧНЫЕ методы для назначения в Button.onClick инспектора ===

    public void Open()
    {
        gameObject.SetActive(true);
        RefreshTabs();
        Refresh();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void OnUpgradesTabClicked() => SwitchTab(Tab.Upgrades);
    public void OnColorsTabClicked()   => SwitchTab(Tab.Colors);
    public void OnEffectsTabClicked()  => SwitchTab(Tab.Effects);

    // === служебное ===

    private void SwitchTab(Tab tab)
    {
        // Защита от двойной подписки (инспектор + код) и от перестройки
        // списка при повторном клике на уже активную вкладку.
        if (activeTab == tab)
            return;

        activeTab = tab;
        RefreshTabs();
        Refresh();
    }

    private void ApplyShopTitle()
    {
        if (shopTitle == null)
        {
            Debug.LogWarning("ShopManager: shopTitle не назначен в инспекторе.");
            return;
        }

        string title = LocalizationService.Get("shop");

        if (string.IsNullOrEmpty(title))
        {
            title = "Shop";
        }

        shopTitle.text = title;
    }

    private void RefreshTabs()
    {
        SetTabVisual(upgradesTab, upgradesTabText, Tab.Upgrades, 0);
        SetTabVisual(colorsTab,   colorsTabText,   Tab.Colors,   1);
        SetTabVisual(effectsTab,  effectsTabText,  Tab.Effects,  2);
    }

    private void SetTabVisual(Button btn, TMP_Text label, Tab tab, int index)
    {
        bool active = (activeTab == tab);

        // Ключ СВОЕЙ вкладки, а не глобального activeTab — это и чинит баг.
        if (label != null)
            label.text = LocalizationService.Get(TabTitleKey(tab));

        if (btn != null && btn.image != null
            && originalTabImageColors != null
            && index >= 0 && index < originalTabImageColors.Length)
        {
            Color baseCol = originalTabImageColors[index];
            btn.image.color = active
                ? baseCol
                : new Color(baseCol.r * 0.6f, baseCol.g * 0.6f, baseCol.b * 0.6f, baseCol.a);
        }
    }

    private static string TabTitleKey(Tab tab)
    {
        switch (tab)
        {
            case Tab.Colors:  return "tab_colors";
            case Tab.Effects: return "tab_effects";
            default:          return "tab_upgrades";
        }
    }

    private void CacheOriginalTabColors()
    {
        originalTabImageColors = new Color[3];
        originalTabImageColors[0] = GetImageColor(upgradesTab);
        originalTabImageColors[1] = GetImageColor(colorsTab);
        originalTabImageColors[2] = GetImageColor(effectsTab);
    }

    private static Color GetImageColor(Button b)
    {
        if (b != null && b.image != null)
            return b.image.color;
        return Color.white;
    }

    private void Refresh()
    {
        UpdateCoins();
        RebuildList();
    }

    private void UpdateCoins()
    {
        if (coinsText == null)
            return;

        int coins = (SaveService.IsLoaded && SaveService.Data != null)
            ? SaveService.Data.coins
            : 0;

        coinsText.text = coins.ToString("N0");
    }

    private void RebuildList()
    {
        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            if (spawned[i] != null)
                Destroy(spawned[i].gameObject);
        }
        spawned.Clear();

        if (content == null || itemPrefab == null || ShopService.Database == null)
            return;

        List<ShopItem> items = GetItemsForTab();
        var save = SaveService.IsLoaded ? SaveService.Data : null;

        for (int i = 0; i < items.Count; i++)
        {
            ShopItemView view = Instantiate(itemPrefab, content);
            view.Setup(items[i], save);
            spawned.Add(view);
        }
    }

    private List<ShopItem> GetItemsForTab()
    {
        switch (activeTab)
        {
            case Tab.Colors:  return ShopService.Database.GetCosmetics(CosmeticKind.ZoneColors);
            case Tab.Effects: return ShopService.Database.GetCosmetics(CosmeticKind.HitEffects);
            default:          return ShopService.Database.GetUpgrades();
        }
    }
}