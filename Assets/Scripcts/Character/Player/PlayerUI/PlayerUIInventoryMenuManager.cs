using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerUIInventoryMenuManager : MonoBehaviour
{
    [Header("Menu")]
    public GameObject menu;

    [Header("Inventory Slots")]
    public GameObject slotPrefab;
    public List<GameObject> showList = new List<GameObject>();

    [Header("Show Info")]
    public GameObject showInfoWindow;
    public TextMeshProUGUI showInfoNameText;
    public Image showInfoIcon;
    public TextMeshProUGUI showInfoAmountText;
    public TextMeshProUGUI showInfoDescriptionText;
    public TextMeshProUGUI showInfoDamageText;

    [Header("ALL")]
    public GameObject allInventory;

    public void OpenInventoryMenu()
    {
        Refresh(0);
        menu.SetActive(true);
        showInfoWindow.SetActive(false);
        PlayerUIManager.instance.playerUIHudManager.ToggleHUD(false);
        PlayerUIManager.instance.menuWindowIsOpen = true;
    }

    public void CloseInventoryMenu()
    {
        menu.SetActive(false);
        showInfoWindow.SetActive(false);
        PlayerUIManager.instance.playerUIHudManager.ToggleHUD(false);
        PlayerUIManager.instance.menuWindowIsOpen = false;
    }

    public void ShowInfo(Item item)
    {
        showInfoWindow.SetActive(true);
        showInfoNameText.text = item.itemName;
        showInfoIcon.sprite = item.itemIcon;
        if (item is QuickSlotItem quickSlotItem)
        {
            showInfoAmountText.text = quickSlotItem.GetAmountOfItem(NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerManager>()).ToString() + "/999";
        }
        else if (item is RangedProjectileItem rangedProjectileItem)
        {
            showInfoAmountText.text = rangedProjectileItem.currentAmmoAmount.ToString() + "/" + rangedProjectileItem.maxAmmoAmount.ToString();
        }
        else
        {
            showInfoAmountText.text = "";
        }


        showInfoDescriptionText.text = "  " + item.itemDescription;

        string damageText = "";
        if (item is WeaponItem weapon)
        {
            damageText = $"Physical: {weapon.physicalDamage}\nMagic: {weapon.magicalDamage}\nFire: {weapon.fireDamage}\nLightning: {weapon.lightningDamage}\nHoly: {weapon.holyDamage}";
        }

        showInfoDamageText.text = damageText;
    }

    private void Refresh(int type)
    {
        foreach (GameObject slot in showList)
        {
            Destroy(slot);
        }
        showList.Clear();

        List<Item> allItems = GetAllItems();
        switch (type)
        {
            case 0:             // ALL
                foreach (var item in allItems)
                {
                    GameObject slot = Instantiate(slotPrefab, allInventory.transform);
                    slot.GetComponent<UI_InventoryMenuSlot>().SetItem(item);
                    showList.Add(slot);
                }
                break;
            case 1:             // Equipment
                foreach (var item in allItems)
                {
                    if (item is EquipmentItem)
                    {
                        GameObject slot = Instantiate(slotPrefab, allInventory.transform);
                        slot.GetComponent<UI_InventoryMenuSlot>().SetItem(item);
                        showList.Add(slot);
                    }
                }
                break;
            case 2:             // SPELLS
                foreach (var item in allItems)
                {
                    if (item is SpellItem)
                    {
                        GameObject slot = Instantiate(slotPrefab, allInventory.transform);
                        slot.GetComponent<UI_InventoryMenuSlot>().SetItem(item);
                        showList.Add(slot);
                    }
                }
                break;
            case 3:             // PROJECTILES And QUICKSLOTITEM
                foreach (var item in allItems)
                {
                    if (item is RangedProjectileItem || item is QuickSlotItem)
                    {
                        GameObject slot = Instantiate(slotPrefab, allInventory.transform);
                        slot.GetComponent<UI_InventoryMenuSlot>().SetItem(item);
                        showList.Add(slot);
                    }
                }
                break;
            case 4:             // ASH OF WAR
                foreach (var item in allItems)
                {
                    if (item is AshOfWar)
                    {
                        GameObject slot = Instantiate(slotPrefab, allInventory.transform);
                        slot.GetComponent<UI_InventoryMenuSlot>().SetItem(item);
                        showList.Add(slot);
                    }
                }
                break;
        }
    }

    private List<Item> GetAllItems()
    {
        var player = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerManager>();
        var inventoryManager = player.playerInventoryManager;
        List<Item> allItems = new List<Item>();

        foreach (var item in inventoryManager.characterInventory)
            if (item != null)
                allItems.Add(Instantiate(item));
        foreach (var item in inventoryManager.spellInventory)
            if (item != null)
                allItems.Add(Instantiate(item));
        foreach (var item in inventoryManager.quickSlotItemInventory)
            if (item != null)
                allItems.Add(Instantiate(item));

        foreach (var item in inventoryManager.weaponsInLeftHand)
            if (item != null && item.itemID != WorldItemDatabase.instance.unarmedWeapon.itemID)
                allItems.Add(Instantiate(item));
        foreach (var item in inventoryManager.weaponsInRightHand)
            if (item != null && item.itemID != WorldItemDatabase.instance.unarmedWeapon.itemID)
                allItems.Add(Instantiate(item));

        if (inventoryManager.headEquipment != null)
            allItems.Add(Instantiate(inventoryManager.headEquipment));
        if (inventoryManager.bodyEquipment != null)
            allItems.Add(Instantiate(inventoryManager.bodyEquipment));
        if (inventoryManager.legEquipment != null)
            allItems.Add(Instantiate(inventoryManager.legEquipment));
        if (inventoryManager.handEquipment != null)
            allItems.Add(Instantiate(inventoryManager.handEquipment));

        if (inventoryManager.mainProjectile != null)
            allItems.Add(Instantiate(inventoryManager.mainProjectile));
        if (inventoryManager.secondaryProjectile != null)
            allItems.Add(Instantiate(inventoryManager.secondaryProjectile));

        allItems.Sort((x, y) => x.itemID.CompareTo(y.itemID));

        return allItems;
    }

    public void RefreshAll()
    {
        Refresh(0);
    }

    public void RefreshSpells()
    {
        Refresh(2);
    }

    public void RefreshEquipment()
    {
        Refresh(1);
    }

    public void RefreshProjectilesAndQuickSlotItems()
    {
        Refresh(4);
    }

    public void RefreshAshOfWar()
    {
        Refresh(4);
    }

}
