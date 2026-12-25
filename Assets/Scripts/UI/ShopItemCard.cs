// ============================================================
// Title:       ShopItemCard
// Version:     1.3
// Written by:  Ashar
// Updated by:  Ali (v1.1: shooters open the upgrade bars window,
//              v1.2: every weapon does)
//              Ashar (v1.3: shows the weapon's picture and price)
// Description: One item in the shop (the ShopItemCard prefab).
//              Drag the item asset into Item. Shows its name and
//              level, and the buttons that fit:
//              not owned = Buy, owned = Equip + Refund + Upgrade.
//              Refund is hidden for starting items and greyed out
//              while equipped. Buy/Refund open the pop-ups in
//              ShopPopups, Upgrade opens WeaponUpgradeUI.
//              Shooters have no level, just upgrade bars.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemCard : MonoBehaviour
{
    public WeaponData item;

    [Header("Card parts")]
    public Image picture;
    public Text nameText;
    public Text detailText;     //the price, or the level once owned
    public Button buyButton;
    public Button upgradeButton;
    public Button refundButton;
    public Button equipButton;
    public Text equipLabel;

    //every card showing, so one purchase can update them all
    private static readonly List<ShopItemCard> cards = new List<ShopItemCard>();

    //LISTENERS
    void Awake()
    {
        buyButton.onClick.AddListener(() => ShopPopups.Instance.OpenBuy(this));
        upgradeButton.onClick.AddListener(Upgrade);
        refundButton.onClick.AddListener(() => ShopPopups.Instance.OpenRefund(this));
        equipButton.onClick.AddListener(Equip);
    }

    void OnEnable()
    {
        cards.Add(this);
        Refresh();
    }

    void OnDisable()
    {
        cards.Remove(this);
    }

    //REFRESH
    public static void RefreshAll()
    {
        foreach (ShopItemCard card in cards)
            card.Refresh();
    }

    public void Refresh()
    {
        if (item == null)
        {
            nameText.text = "No item";
            return;
        }

        bool owned = ProfileManager.Owns(item);
        bool equipped = ProfileManager.IsEquipped(item);

        bool shooter = item is ShooterData;

        nameText.text = item.displayName;
        detailText.text = !owned ? item.coinCost + " coins" : shooter ? "Owned" : "Level " + ProfileManager.GetLevel(item);
        picture.sprite = item.icon;

        buyButton.gameObject.SetActive(!owned);
        equipButton.gameObject.SetActive(owned);
        upgradeButton.gameObject.SetActive(owned);
        refundButton.gameObject.SetActive(owned && !item.unlocked);   //starting items can't be refunded

        equipButton.interactable = !equipped;
        equipLabel.text = equipped ? "EQUIPPED" : "EQUIP";
        refundButton.interactable = !equipped;                        //unequip first
    }

    //BUTTONS
    void Upgrade()
    {
        if (WeaponUpgradeUI.Instance != null)
            WeaponUpgradeUI.Instance.Open(item);
        else
            Debug.LogWarning("No upgrade window in this scene, run Tools > Build Weapon Upgrades");
    }

    void Equip()
    {
        ProfileManager.Equip(item);
        if (item != null)
            Debug.Log("Equipped " + item.displayName);
        RefreshAll();   //the replaced item needs updating too
    }
}
