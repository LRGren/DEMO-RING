using UnityEngine;
using TMPro;
using Unity.Netcode;

public class UI_InventoryMenuSlot : MonoBehaviour
{
    public Item item;
    public GameObject slotIcon;
    public TextMeshProUGUI slotAmountText;

    public void SetItem(Item newItem)
    {
        item = newItem;
        slotIcon.GetComponent<UnityEngine.UI.Image>().sprite = item.itemIcon;
        slotAmountText.text = item switch
        {
            WeaponItem weapon when weapon.weaponLevel > 0 => $"+{weapon.weaponLevel}",
            QuickSlotItem quick => $"x{quick.GetAmountOfItem(NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerManager>())}",
            RangedProjectileItem projectile => $"x{projectile.currentAmmoAmount}",
            _ => ""
        };
    }

    public void ShowInfo()
    {
        PlayerUIManager.instance.playerUIInventoryMenuManager.ShowInfo(item);
    }

    public void Use()
    {

    }
}
