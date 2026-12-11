using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItemView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descText;
    [SerializeField] private TMP_Text statusText;   // "Ур. 1/2" / "Куплено" / ""
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionText;

    private ShopItem item;
    private SaveData save;

    public void Setup(ShopItem item, SaveData save)
    {
        this.item = item;
        this.save = save;

        if (icon != null) icon.sprite = item.icon;
        if (titleText != null) titleText.text = LocalizationService.Get(item.titleKey);
        if (descText != null) descText.text = LocalizationService.Get(item.descriptionKey);

        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(OnAction);
        }

        RefreshState();
    }

    private void OnAction()
    {
        if (item == null) return;
        ShopService.BuyOrEquip(item);
        // save может смениться по ссылке? SaveService.Data тот же объект, но перечитаем на всякий.
        save = SaveService.IsLoaded ? SaveService.Data : null;
        RefreshState();
    }

    public void Refresh()
    {
        RefreshState();
    }

    private void RefreshState()
    {
        if (item == null) return;

        if (item.type == ShopItemType.Upgrade)
            RefreshUpgrade();
        else
            RefreshCosmetic();
    }

    private void RefreshUpgrade()
    {
        int level = GetLevel();
        int max = item.maxLevel;

        if (statusText != null)
            statusText.text = LocalizationService.Format("shop_level", level, max);

        if (level >= max)
        {
            SetAction(LocalizationService.Get("shop_maxed"), false, null);
            return;
        }

        int price = item.upgradePrices[level];
        bool afford = save != null && save.coins >= price;
        SetAction(LocalizationService.Format("shop_buy_price", price), afford, price);
    }

    private void RefreshCosmetic()
    {
        bool owned = ShopService.IsOwned(item, save);
        bool equipped = ShopService.IsEquipped(item, save);

        if (statusText != null)
            statusText.text = owned ? LocalizationService.Get("shop_owned") : string.Empty;

        if (!owned)
        {
            bool afford = save != null && save.coins >= item.price;
            SetAction(LocalizationService.Format("shop_buy_price", item.price), afford, item.price);
            return;
        }

        if (equipped)
            SetAction(LocalizationService.Get("shop_unequip"), true, null);
        else
            SetAction(LocalizationService.Get("shop_equip"), true, null);
    }

    private void SetAction(string label, bool interactable, int? price)
    {
        if (actionText != null) actionText.text = label;
        if (actionButton != null)
        {
            actionButton.interactable = interactable;
            // если не хватает монет — показываем «мало», но кнопку можно оставить кликабельной-неактивной
            if (!interactable && price.HasValue)
                actionText.text = LocalizationService.Get("shop_not_enough");
        }
    }

    private int GetLevel()
    {
        if (save == null) return 0;
        switch (item.upgradeEffect)
        {
            case UpgradeEffect.ReducePickCooldown: return save.cooldownUpgradeLevel;
            case UpgradeEffect.AddStartTime:       return save.startTimeUpgradeLevel;
            case UpgradeEffect.AddLimitedTap:      return save.extraTapUpgradeLevel;
            case UpgradeEffect.AddPerfectBonus:    return save.perfectBonusUpgradeLevel;
            default: return 0;
        }
    }
}