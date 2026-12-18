using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using TMPro;
using System;

public class PlayerUIHudManager : MonoBehaviour
{
    [Header("Canvas Groups")]
    public CanvasGroup[] canvasGroups;

    [Header("Stat Bar")]
    [SerializeField] private UI_StatBar healthBar;
    [SerializeField] private UI_StatBar staminaBar;
    [SerializeField] private UI_StatBar focusBar;

    [Header("Quick Slots")]
    [SerializeField] private TextMeshProUGUI currentAshOfWarText;
    [SerializeField] private Image rightWeaponQuickSlotUI;
    [SerializeField] private Image rightWeaponAshOfWarQuickSlotUI;
    [SerializeField] private Image leftWeaponQuickSlotUI;
    [SerializeField] private Image leftWeaponAshOfWarQuickSlotUI;
    [SerializeField] private Image spellQuickSlotUI;
    [SerializeField] private Image quickSlotItemUI;
    [SerializeField] private TextMeshProUGUI quickSlotItemCount;

    [Header("Projectile Slots")]
    [SerializeField] GameObject projectileSlotsGameobject;
    [SerializeField] Image mainProjectileQuickSlotUI;
    [SerializeField] TextMeshProUGUI mainProjectileCount;
    [SerializeField] Image secondaryProjectileQuickSlotUI;
    [SerializeField] TextMeshProUGUI secondaryProjectileCount;

    [Header("Boss HP Bar")]
    public Transform bossHPBarParent;
    public GameObject bossHPBarObject;

    [Header("Crosshair")]
    public GameObject crosshair;

    [Header("Gold")]
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI goldAdditionText;

    public void ToggleHUD(bool status)
    {
        if (status)
        {
            foreach (CanvasGroup canvasGroup in canvasGroups)
            {
                canvasGroup.alpha = 1f;
            }
        }
        else
        {
            foreach (CanvasGroup canvasGroup in canvasGroups)
            {
                canvasGroup.alpha = 0f;
            }
        }
    }

    public void RefreshHUD()
    {
        healthBar.gameObject.SetActive(false);
        healthBar.gameObject.SetActive(true);

        staminaBar.gameObject.SetActive(false);
        staminaBar.gameObject.SetActive(true);
    }

    public void RefreshHUDFromPlayer(PlayerManager player)
    {
        if (player == null || !player.IsOwner)
            return;

        var network = player.playerNetworkManager;
        var inventory = player.playerInventoryManager;

        SetMaxHealthValue(network.maxHealth.Value);
        SetMaxStaminaValue(network.maxStamina.Value);
        SetMaxFocusValue(network.maxFocus.Value);
        healthBar.SetStat(network.currentHealth.Value);
        staminaBar.SetStat(Mathf.RoundToInt(network.currentStamina.Value));
        focusBar.SetStat(network.currentFocusPoints.Value);

        SetAshOfWarText();
        SetRightWeapon(inventory.currentRightHandWeapon);
        SetLeftWeapon(inventory.currentLeftHandWeapon);
        SetSpellItemQuickSlotIcon(network.currentSpellID.Value);
        SetQuickSlotItemQuickSlotIcon(network.currentQuickSlotItemID.Value, player);

        SetMainProjectileItemQuickSlotIcon(inventory.mainProjectile);
        SetSecondaryProjectileItemQuickSlotIcon(inventory.secondaryProjectile);
        ToggleProjectileSlotsGameobject(inventory.currentRightHandWeapon?.weaponClass == WeaponClass.Bow
            || inventory.currentLeftHandWeapon?.weaponClass == WeaponClass.Bow);
        crosshair.SetActive(network.isAiming.Value);
    }

    public void SetNewHealthValue(int oldValue, int newValue)
    {
        healthBar.SetStat(newValue);
    }

    public void SetMaxHealthValue(int maxHealth)
    {
        healthBar.SetMaxStat(maxHealth);
    }

    public void SetNewStaminaValue(float oldValue, float newValue)
    {
        staminaBar.SetStat(Mathf.RoundToInt(newValue));
    }

    public void SetMaxStaminaValue(int maxStamina)
    {
        staminaBar.SetMaxStat(maxStamina);
    }

    public void SetNewFocusValue(int oldValue, int newValue)
    {
        focusBar.SetStat(newValue);
    }

    public void SetMaxFocusValue(int maxFocus)
    {
        focusBar.SetMaxStat(maxFocus);
    }

    public void SetRightWeaponQuickSlotIcon(int weaponID)
    {
        WeaponItem weapon = WorldItemDatabase.instance.GetWeaponByID(weaponID);

        if (weapon == null)
        {
            //Debug.Log("Weapon not found in database for ID: " + weaponID);
            rightWeaponQuickSlotUI.enabled = false;
            rightWeaponQuickSlotUI.sprite = null;
            return;
        }

        if (weapon.itemIcon == null)
        {
            //Debug.Log("Weapon icon not found for weapon: " + weapon.itemName);
            rightWeaponQuickSlotUI.enabled = false;
            rightWeaponQuickSlotUI.sprite = null;
            return;
        }

        rightWeaponQuickSlotUI.sprite = weapon.itemIcon;
        rightWeaponQuickSlotUI.enabled = true;
    }

    public void SetLeftWeaponQuickSlotIcon(int weaponID)
    {
        WeaponItem weapon = WorldItemDatabase.instance.GetWeaponByID(weaponID);

        if (weapon == null)
        {
            //Debug.Log("Weapon not found in database for ID: " + weaponID);
            leftWeaponQuickSlotUI.enabled = false;
            leftWeaponQuickSlotUI.sprite = null;
            return;
        }

        if (weapon.itemIcon == null)
        {
            //Debug.Log("Weapon icon not found for weapon: " + weapon.itemName);
            leftWeaponQuickSlotUI.enabled = false;
            leftWeaponQuickSlotUI.sprite = null;
            return;
        }

        leftWeaponQuickSlotUI.sprite = weapon.itemIcon;
        leftWeaponQuickSlotUI.enabled = true;
    }

    public void SetRightWeapon(WeaponItem weaponItem)
    {
        SetRightWeaponQuickSlotIcon(weaponItem != null ? weaponItem.itemID : -1);

        if (weaponItem == null || weaponItem.itemID == WorldItemDatabase.instance.unarmedWeapon.itemID)
        {
            rightWeaponAshOfWarQuickSlotUI.sprite = WorldItemDatabase.instance.noneAshOfWarSprite;
            rightWeaponAshOfWarQuickSlotUI.enabled = false;
            return;
        }
        rightWeaponAshOfWarQuickSlotUI.enabled = true;
        var ashOfWar = weaponItem.ashOfWar_Action;
        rightWeaponAshOfWarQuickSlotUI.sprite = ashOfWar != null && ashOfWar.itemIcon != null
            ? ashOfWar.itemIcon
            : WorldItemDatabase.instance.noneAshOfWarSprite;
    }

    public void SetLeftWeapon(WeaponItem weaponItem)
    {
        SetLeftWeaponQuickSlotIcon(weaponItem != null ? weaponItem.itemID : -1);
        if (weaponItem == null || weaponItem.itemID == WorldItemDatabase.instance.unarmedWeapon.itemID)
        {
            leftWeaponAshOfWarQuickSlotUI.sprite = WorldItemDatabase.instance.noneAshOfWarSprite;
            leftWeaponAshOfWarQuickSlotUI.enabled = false;
            return;
        }
        leftWeaponAshOfWarQuickSlotUI.enabled = true;
        var ashOfWar = weaponItem.ashOfWar_Action;
        leftWeaponAshOfWarQuickSlotUI.sprite = ashOfWar != null && ashOfWar.itemIcon != null
            ? ashOfWar.itemIcon
            : WorldItemDatabase.instance.noneAshOfWarSprite;
    }

    public void SetAshOfWarText()
    {
        var player = NetworkManager.Singleton?.LocalClient?.PlayerObject?.GetComponent<PlayerManager>();
        if (player == null)
        {
            currentAshOfWarText.text = "———————————————\nNone Ash Of War\n———————————————";
            return;
        }
        var currentWeaponToPerformAshOfWar = player.playerCombatManager.ReadOnly_SelectWeaponToPerformAshOfWar();
        if (currentWeaponToPerformAshOfWar == null || currentWeaponToPerformAshOfWar.itemID == WorldItemDatabase.instance.unarmedWeapon.itemID || currentWeaponToPerformAshOfWar.ashOfWar_Action == null)
        {
            currentAshOfWarText.text = "———————————————\nNone Ash Of War\n———————————————";
            return;
        }
        currentAshOfWarText.text = "———————————————\n" + currentWeaponToPerformAshOfWar.ashOfWar_Action.itemName + "\n———————————————";
    }

    public void SetSpellItemQuickSlotIcon(int spellID)
    {
        SpellItem spell = WorldItemDatabase.instance.GetSpellByID(spellID);

        if (spell == null)
        {
            //Debug.Log("Spell not found in database for ID: " + spellID);
            spellQuickSlotUI.enabled = false;
            spellQuickSlotUI.sprite = null;
            return;
        }

        if (spell.itemIcon == null)
        {
            //Debug.Log("Spell icon not found for spell: " + spell.itemName);
            spellQuickSlotUI.enabled = false;
            spellQuickSlotUI.sprite = null;
            return;
        }

        spellQuickSlotUI.sprite = spell.itemIcon;
        spellQuickSlotUI.enabled = true;
    }

    public void SetQuickSlotItemQuickSlotIcon(int quickSlotItemID)
    {
        var playerObject = NetworkManager.Singleton?.LocalClient?.PlayerObject;
        SetQuickSlotItemQuickSlotIcon(quickSlotItemID, playerObject != null ? playerObject.GetComponent<PlayerManager>() : null);
    }

    private void SetQuickSlotItemQuickSlotIcon(int quickSlotItemID, PlayerManager player)
    {
        QuickSlotItem quickSlotItem = WorldItemDatabase.instance.GetQuickSlotItemByID(quickSlotItemID);

        if (quickSlotItem == null)
        {
            //Debug.Log("Quick Slot Item not found in database for ID: " + quickSlotItemID);
            quickSlotItemUI.enabled = false;
            quickSlotItemUI.sprite = null;
            quickSlotItemCount.enabled = false;
            return;
        }

        if (quickSlotItem.itemIcon == null)
        {
            //Debug.Log("Quick Slot Item icon not found for item: " + quickSlotItem.itemName);
            quickSlotItemUI.enabled = false;
            quickSlotItemUI.sprite = null;
            quickSlotItemCount.enabled = false;
            return;
        }

        quickSlotItemUI.sprite = quickSlotItem.itemIcon;
        quickSlotItemUI.enabled = true;

        var current = player != null ? player.playerInventoryManager.currentQuickSlotItem : null;
        SetQuickSlotCountText(current != null ? current.GetAmountOfItem(player) : 0, current != null && current.isConsumable);
    }

    public void SetQuickSlotCountText(int count, bool isConsumable)
    {
        if (isConsumable)
        {
            quickSlotItemCount.text = count.ToString();
            quickSlotItemCount.enabled = true;
        }
        else
        {
            quickSlotItemCount.text = "";
            quickSlotItemCount.enabled = false;
        }
    }

    public void SetMainProjectileItemQuickSlotIcon(RangedProjectileItem projectileSlotItem)
    {
        if (projectileSlotItem == null)
        {
            mainProjectileQuickSlotUI.enabled = false;
            mainProjectileQuickSlotUI.sprite = null;
            mainProjectileCount.enabled = false;
            return;
        }

        if (projectileSlotItem.itemIcon == null)
        {
            mainProjectileQuickSlotUI.enabled = false;
            mainProjectileQuickSlotUI.sprite = null;
            mainProjectileCount.enabled = false;
            return;
        }

        mainProjectileQuickSlotUI.gameObject.SetActive(true);
        mainProjectileQuickSlotUI.sprite = projectileSlotItem.itemIcon;
        mainProjectileQuickSlotUI.enabled = true;

        mainProjectileCount.gameObject.SetActive(true);
        mainProjectileCount.text = projectileSlotItem.currentAmmoAmount.ToString();
        mainProjectileCount.enabled = true;
    }

    public void SetSecondaryProjectileItemQuickSlotIcon(RangedProjectileItem projectileSlotItem)
    {
        if (projectileSlotItem == null)
        {
            secondaryProjectileQuickSlotUI.enabled = false;
            secondaryProjectileQuickSlotUI.sprite = null;
            secondaryProjectileCount.enabled = false;
            return;
        }

        if (projectileSlotItem.itemIcon == null)
        {
            secondaryProjectileQuickSlotUI.enabled = false;
            secondaryProjectileQuickSlotUI.sprite = null;
            secondaryProjectileCount.enabled = false;
            return;
        }

        secondaryProjectileQuickSlotUI.gameObject.SetActive(true);
        secondaryProjectileQuickSlotUI.sprite = projectileSlotItem.itemIcon;
        secondaryProjectileQuickSlotUI.enabled = true;

        secondaryProjectileCount.gameObject.SetActive(true);
        secondaryProjectileCount.text = projectileSlotItem.currentAmmoAmount.ToString();
        secondaryProjectileCount.enabled = true;
    }

    public void ToggleProjectileSlotsGameobject(bool status)
    {
        projectileSlotsGameobject.SetActive(status);
    }

    public void UpdateGoldText(int newGoldAmount, bool animation = false)
    {
        if (!animation)
            goldText.text = newGoldAmount.ToString();
        else
            StartCoroutine(UpdateGoldTextWithAnimation(newGoldAmount, 1f));
    }
    public void ShowGoldAdditionText(int goldAdded)
    {
        goldAdditionText.text = goldAdded.ToString("+0;-0;0");
        StartCoroutine(FadeInThenFadeOutText(0.5f, 1f, goldAdditionText));
    }
    private IEnumerator UpdateGoldTextWithAnimation(int newGoldAmount, float duration)
    {
        int currentGold = int.Parse(goldText.text);
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            int interpolatedGold = Mathf.RoundToInt(Mathf.Lerp(currentGold, newGoldAmount, t));
            goldText.text = interpolatedGold.ToString();
            yield return null;
        }

        goldText.text = newGoldAmount.ToString();
    }
    private IEnumerator FadeInThenFadeOutText(float fadeInDuration, float fadeOutDuration, TextMeshProUGUI textElement)
    {
        // Fade in
        yield return StartCoroutine(FadeTextTo(1f, fadeInDuration, textElement));

        // Wait for a moment before fading out
        yield return new WaitForSeconds(0.5f);

        // Fade out
        yield return StartCoroutine(FadeTextTo(0f, fadeOutDuration, textElement));
    }
    private IEnumerator FadeTextTo(float targetAlpha, float duration, TextMeshProUGUI textElement)
    {
        float startAlpha = textElement.alpha;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / duration);
            textElement.alpha = newAlpha;
            yield return null;
        }

        textElement.alpha = targetAlpha;
    }
}
