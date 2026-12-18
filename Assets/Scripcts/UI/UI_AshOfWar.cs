using UnityEngine;
using UnityEngine.UI;

public class UI_AshOfWar : MonoBehaviour
{
    public AshOfWar ashOfWar;
    public Image ashOfWarIcon;
    private WeaponItem sourceWeapon;

    public void SetAshOfWar(AshOfWar newAshOfWar, WeaponItem source = null)
    {
        ashOfWar = newAshOfWar;
        sourceWeapon = source;
        ashOfWarIcon.sprite = ashOfWar.itemIcon;
    }

    public void SetAshOfWar()
    {
        var menu = PlayerUIManager.instance.playerUISiteOfGraceManager.playerUIWeaponMenuManager;
        if (menu.currentWeaponSlot != null && menu.currentWeaponSlot.ApplyAshOfWar(ashOfWar, sourceWeapon))
        {
            PlayerUIManager.instance.PlayExchangeAshOfWarSoundFX();
            menu.HideSwitchAshOfWarMenu();
        }
    }
}
