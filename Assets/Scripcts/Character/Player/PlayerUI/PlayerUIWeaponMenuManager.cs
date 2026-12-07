using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using System.Linq;

public class PlayerUIWeaponMenuManager : MonoBehaviour
{
    [Header("Menu")]
    public GameObject menu;

    [Header("Switch Ash Of War Menu")]
    public GameObject switchAshOfWarMenu;

    [Header("Weapon Slots")]
    public UI_WeaponSlot currentWeaponSlot;
    public GameObject slotPrefab;
    public GameObject waepons;
    public List<WeaponItem> weaponItems = new List<WeaponItem>();
    private List<GameObject> showList = new List<GameObject>();
    public Button exit;

    [Header("Ash Of War Select Window")]
    public GameObject ashOfWarSelectWindow;
    public GameObject ashOfWarSlotPrefab;
    public GameObject ashOfWarSlotsParent;
    public List<GameObject> ashOfWarShowList = new List<GameObject>();
    public Button cancel;

    public void OpenMenu()
    {
        RefreshWeaponsWindow();
        menu.SetActive(true);
        switchAshOfWarMenu.SetActive(false);
    }

    public void CloseMenu()
    {
        menu.SetActive(false);
        switchAshOfWarMenu.SetActive(false);
    }

    public void OpenSwitchAshOfWarMenu()
    {
        if (currentWeaponSlot == null || currentWeaponSlot.weaponItem == null)
            return;

        RefreshAshOfWarSelectWindow();
        ashOfWarSelectWindow.SetActive(true);
        cancel.Select();
    }

    public void CloseSwitchAshOfWarMenu()
    {
        ashOfWarSelectWindow.SetActive(false);
        exit.Select();
    }

    public void RefreshWeaponsWindow()
    {
        foreach (Transform child in waepons.transform)
        {
            Destroy(child.gameObject);
        }

        showList.Clear();
        weaponItems.Clear();
        currentWeaponSlot = null;

        var player = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerManager>();
        if (player != null)
        {
            foreach (var item in player.playerInventoryManager.characterInventory)
            {
                if (item != null && item is WeaponItem && item.itemID != WorldItemDatabase.instance.unarmedWeapon.itemID)
                {
                    weaponItems.Add((WeaponItem)item);
                }
            }
            foreach (var item in player.playerInventoryManager.weaponsInLeftHand)
            {
                if (item != null && item.itemID != WorldItemDatabase.instance.unarmedWeapon.itemID)
                {
                    weaponItems.Add(item);
                }
            }
            foreach (var item in player.playerInventoryManager.weaponsInRightHand)
            {
                if (item != null && item.itemID != WorldItemDatabase.instance.unarmedWeapon.itemID)
                {
                    weaponItems.Add(item);
                }
            }

            int index = 0;
            foreach (var weapon in weaponItems.Distinct())
            {
                GameObject slot = Instantiate(slotPrefab, waepons.transform);
                slot.GetComponent<UI_WeaponSlot>().SetWeaponItem(weapon);
                slot.GetComponent<UI_WeaponSlot>().slotIndex = index;
                slot.name = "WeaponSlot_" + index.ToString();
                slot.GetComponent<Button>().onClick.AddListener(() => OpenSwitchAshOfWarMenu());
                index++;
                showList.Add(slot);
            }
        }
    }

    public void RefreshAshOfWarSelectWindow()
    {
        foreach (Transform child in ashOfWarSlotsParent.transform)
        {
            Destroy(child.gameObject);
        }

        ashOfWarShowList.Clear();
        var player = NetworkManager.Singleton?.LocalClient?.PlayerObject?.GetComponent<PlayerManager>();
        var selectedWeapon = currentWeaponSlot != null ? currentWeaponSlot.weaponItem : null;
        if (player == null || selectedWeapon == null)
            return;

        if (selectedWeapon.ashOfWar_Action != null)
            AddAshOfWarSlot(selectedWeapon.ashOfWar_Action, selectedWeapon);

        foreach (var item in player.playerInventoryManager.characterInventory)
        {
            if (item is AshOfWar ashOfWar &&
                ashOfWar.usableWeaponClasses?.Contains(selectedWeapon.weaponClass) == true)
                AddAshOfWarSlot(ashOfWar);
        }

        foreach (var weapon in weaponItems.Distinct())
        {
            if (weapon == null || weapon == selectedWeapon || weapon.ashOfWar_Action == null)
                continue;

            var ashOfWar = weapon.ashOfWar_Action;
            if (ashOfWar.usableWeaponClasses?.Contains(selectedWeapon.weaponClass) == true)
                AddAshOfWarSlot(ashOfWar, weapon);
        }
    }

    private void AddAshOfWarSlot(AshOfWar ashOfWar, WeaponItem sourceWeapon = null)
    {
        GameObject slot = Instantiate(ashOfWarSlotPrefab, ashOfWarSlotsParent.transform);
        slot.GetComponent<UI_AshOfWar>().SetAshOfWar(ashOfWar, sourceWeapon);
        slot.name = "AshOfWarSlot_" + ashOfWar.itemName;
        ashOfWarShowList.Add(slot);
    }

    public void SetCurrentWeaponSlot(UI_WeaponSlot newCurrentWeaponSlot)
    {
        currentWeaponSlot = newCurrentWeaponSlot;
    }

}
