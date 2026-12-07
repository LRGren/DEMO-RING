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
        slotAmountText.text = item is QuickSlotItem quickSlotItem ? "x" + quickSlotItem.GetAmountOfItem(NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerManager>()).ToString() : "";

        slotAmountText.text = item is RangedProjectileItem rangedProjectileItem ? "x" + rangedProjectileItem.currentAmmoAmount.ToString() : slotAmountText.text;
    }

    public void ShowInfo()
    {
        PlayerUIManager.instance.playerUIInventoryMenuManager.ShowInfo(item);
    }

    public void Use()
    {

    }
}
