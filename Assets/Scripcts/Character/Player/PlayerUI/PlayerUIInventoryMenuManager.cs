using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerUIInventoryMenuManager : MonoBehaviour
{
    [Header("Menu")]
    public GameObject menu;

    /*[Header("Option")]
    public GameObject optionWindow;
    public Button optionUseButton;
    public Button optionCancelButton;*/

    [Header("Inventory Slots")]
    public GameObject slotPrefab;
    public List<GameObject> showList = new List<GameObject>();

    [Header("Show Info")]
    public GameObject showInfoWindow;
    public TextMeshProUGUI showInfoNameText;
    public Image showInfoIcon;
    public TextMeshProUGUI showInfoAshOfWarText;
    public Image showInfoAshOfWarIcon;
    public TextMeshProUGUI showInfoAmountText;
    public TextMeshProUGUI showInfoDescriptionText;
    public TextMeshProUGUI showInfoDamageText;

    [Header("ALL")]
    public GameObject allInventory;

    public void OpenInventoryMenu()
    {
        Refresh(0);
        menu.SetActive(true);
        PlayerUIManager.instance?.PlayMenuOpenSoundFX();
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
        showInfoNameText.text = item is WeaponItem namedWeapon
            ? PlayerUIWeaponMenuManager.FormatWeaponName(namedWeapon.itemName, namedWeapon.weaponLevel)
            : item.itemName;
        showInfoIcon.sprite = item.itemIcon;
        showInfoAshOfWarText.enabled = item is WeaponItem;
        showInfoAshOfWarIcon.enabled = item is WeaponItem;

        if (item is WeaponItem weaponItem)
        {
            if (weaponItem.ashOfWar_Action != null)
            {
                showInfoAshOfWarIcon.sprite = weaponItem.ashOfWar_Action.itemIcon;
                showInfoAshOfWarText.text = weaponItem.ashOfWar_Action.itemName;
            }
            else
            {
                showInfoAshOfWarIcon.sprite = WorldItemDatabase.instance.noneAshOfWarSprite;
                showInfoAshOfWarText.text = "None";
            }

            showInfoAshOfWarIcon.enabled = true;
        }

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
            var player = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerManager>();

            var damage = weapon.GetPanelDamage(player);
            var scaling = weapon.GetScalingAtLevel(weapon.weaponLevel);
            string Grade(ScalingLevel level) => PlayerUIWeaponMenuManager.ScalingGrade(level);
            damageText = $"Physical: {damage.physical:0.##}\nMagic: {damage.magical:0.##}\nFire: {damage.fire:0.##}\n" +
                         $"Lightning: {damage.lightning:0.##}\nHoly: {damage.holy:0.##}\n" +
                         "<size=78%><color=#DFCA9A>Attribute Scaling</color>\n" +
                         $"STR {Grade(scaling.STH)}<pos=34%>DEX {Grade(scaling.DEX)}<pos=68%>INT {Grade(scaling.INT)}\n" +
                         $"FTH {Grade(scaling.FTH)}<pos=34%>ARC {Grade(scaling.ARC)}</size>";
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
            case 3:             // Others
                foreach (var item in allItems)
                {
                    if (item is not EquipmentItem && item is not SpellItem && item is not AshOfWar)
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
                allItems.Add(item);
        foreach (var item in inventoryManager.spellInventory)
            if (item != null)
                allItems.Add(item);
        foreach (var item in inventoryManager.quickSlotItemInventory)
            if (item != null)
                allItems.Add(item);

        List<WeaponItem> allWeapons = new List<WeaponItem>();
        foreach (var item in inventoryManager.weaponsInLeftHand)
        {
            if (item != null && item.itemID != WorldItemDatabase.instance.unarmedWeapon.itemID)
            {
                allItems.Add(item);
                allWeapons.Add(item);
            }
        }
        foreach (var item in inventoryManager.weaponsInRightHand)
        {
            if (item != null && item.itemID != WorldItemDatabase.instance.unarmedWeapon.itemID)
            {
                allItems.Add(item);
                allWeapons.Add(item);
            }
        }

        if (inventoryManager.headEquipment != null)
            allItems.Add(inventoryManager.headEquipment);
        if (inventoryManager.bodyEquipment != null)
            allItems.Add(inventoryManager.bodyEquipment);
        if (inventoryManager.legEquipment != null)
            allItems.Add(inventoryManager.legEquipment);
        if (inventoryManager.handEquipment != null)
            allItems.Add(inventoryManager.handEquipment);

        if (inventoryManager.mainProjectile != null)
            allItems.Add(inventoryManager.mainProjectile);
        if (inventoryManager.secondaryProjectile != null)
            allItems.Add(inventoryManager.secondaryProjectile);

        foreach (var weapon in allWeapons)
        {
            if (weapon != null && weapon.ashOfWar_Action != null)
                allItems.Add(weapon.ashOfWar_Action);
        }

        allItems.Sort((x, y) => x.itemID.CompareTo(y.itemID));

        return allItems;
    }

    // Inventory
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

    public void RefreshOthers()
    {
        Refresh(3);
    }

    public void RefreshAshOfWar()
    {
        Refresh(4);
    }

}
