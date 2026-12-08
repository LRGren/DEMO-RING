using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class UI_WeaponSlot : MonoBehaviour
{
    public int slotIndex;
    [Header("Weapon Slot")]
    public WeaponItem weaponItem;
    public Image slotIcon;
    public Button selectButton;

    public void Select()
    {
        PlayerUIManager.instance.playerUISiteOfGraceManager.playerUIWeaponMenuManager.SetCurrentWeaponSlot(this);
    }

    public void PressButton()
    {
        PlayerUIManager.instance.playerUISiteOfGraceManager.playerUIWeaponMenuManager.OpenChoicePopUp(selectButton.GetComponent<RectTransform>());
    }

    public void SetWeaponItem(WeaponItem newWeaponItem)
    {
        weaponItem = newWeaponItem;
        slotIcon.sprite = weaponItem.itemIcon;
    }

    public bool ApplyAshOfWar(AshOfWar selectedAshOfWar, WeaponItem sourceWeapon)
    {
        var network = NetworkManager.Singleton;
        var player = network?.LocalClient?.PlayerObject?.GetComponent<PlayerManager>();
        if (weaponItem == null || selectedAshOfWar == null || player == null || !player.IsOwner)
            return false;

        var inventory = player.playerInventoryManager;
        var oldAshOfWar = weaponItem.ashOfWar_Action;
        if (sourceWeapon == weaponItem)
        {
            if (oldAshOfWar != selectedAshOfWar)
                return false;

            inventory.AddItemToInventory(oldAshOfWar);
            weaponItem.ashOfWar_Action = null;
        }
        else
        {
            if (selectedAshOfWar.usableWeaponClasses == null ||
                System.Array.IndexOf(selectedAshOfWar.usableWeaponClasses, weaponItem.weaponClass) < 0)
                return false;

            if (sourceWeapon != null)
            {
                if (sourceWeapon.ashOfWar_Action != selectedAshOfWar)
                    return false;

                sourceWeapon.ashOfWar_Action = null;
            }
            else
            {
                if (!inventory.characterInventory.Contains(selectedAshOfWar))
                    return false;

                inventory.RemoveItemFromInventory(selectedAshOfWar);
            }

            inventory.AddItemToInventory(oldAshOfWar);
            weaponItem.ashOfWar_Action = selectedAshOfWar;
        }

        var hud = PlayerUIManager.instance.playerUIHudManager;
        hud.SetRightWeapon(inventory.currentRightHandWeapon);
        hud.SetLeftWeapon(inventory.currentLeftHandWeapon);
        hud.SetAshOfWarText();

        if (network.IsServer)
            WorldSaveGameManager.instance.SaveGame();
        else
            WorldSaveGameManager.instance.SaveClientInventory();

        return true;
    }
}
