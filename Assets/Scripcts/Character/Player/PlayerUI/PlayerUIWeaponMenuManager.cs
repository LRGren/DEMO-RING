using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using System.Linq;
using TMPro;

public class PlayerUIWeaponMenuManager : MonoBehaviour
{
    [Header("Menu")]
    public GameObject menu;

    [Header("Weapon Slots")]
    public UI_WeaponSlot currentWeaponSlot;
    public GameObject slotPrefab;
    public GameObject waepons;
    public List<WeaponItem> weaponItems = new List<WeaponItem>();
    private List<GameObject> showList = new List<GameObject>();

    [Header("Choice Pop Up")]
    public GameObject choicePopUp;
    public Button switchAshOfWarButtonInChoicePopUp;

    [Header("Ash Of War Select Window")]
    public GameObject ashOfWarSelectWindow;
    public GameObject ashOfWarSlotPrefab;
    public GameObject ashOfWarSlotsParent;
    public List<GameObject> ashOfWarShowList = new List<GameObject>();
    public Button cancel;

    [Header("Upgrade Weapon Menu")]
    public GameObject upgradeWeaponMenu;
    public Button confirmUpgradeButton;
    [SerializeField] private Button cancelUpgradeButton;

    public TextMeshProUGUI preNameText;
    public TextMeshProUGUI postNameText;

    public Image weaponIcon;
    public Image smithingStoneIcon;
    public TextMeshProUGUI smithingStoneAmountText;
    public TextMeshProUGUI smithingStoneInfoText;

    public TextMeshProUGUI preDamageValueText;
    public TextMeshProUGUI postDamageValueText;

    public TextMeshProUGUI preScalingText1;
    public TextMeshProUGUI preScalingText2;

    public TextMeshProUGUI postScalingText1;
    public TextMeshProUGUI postScalingText2;

    public void OpenMenu()
    {
        RefreshWeaponsWindow();
        menu.SetActive(true);
        PlayerUIManager.instance?.PlayMenuOpenSoundFX();

        showList.FirstOrDefault()?.GetComponent<Button>()?.Select();

        choicePopUp.SetActive(false);
        ashOfWarSelectWindow.SetActive(false);
    }

    public void CloseMenu()
    {
        menu.SetActive(false);
        choicePopUp.SetActive(false);
        ashOfWarSelectWindow.SetActive(false);
    }

    // Choice Pop Up
    public void OpenChoicePopUp(RectTransform buttonTransform)
    {
        if (currentWeaponSlot == null || currentWeaponSlot.weaponItem == null || buttonTransform == null)
            return;

        var popup = choicePopUp.GetComponent<RectTransform>();
        var slotRight = new Vector3(buttonTransform.rect.xMax, buttonTransform.rect.center.y, 0f);
        var localPoint = popup.parent.InverseTransformPoint(buttonTransform.TransformPoint(slotRight));

        popup.localPosition = new Vector3(
            localPoint.x - popup.rect.xMin + 12f,
            localPoint.y - 20f,
            popup.localPosition.z);

        choicePopUp.SetActive(true);
        PlayerUIManager.instance?.PlayMenuOpenSoundFX();
        ashOfWarSelectWindow.SetActive(false);
        switchAshOfWarButtonInChoicePopUp.Select();
    }

    public void CloseChoicePopUp()
    {
        PlayerUIManager.instance?.PlayMenuCloseSoundFX();
        choicePopUp.SetActive(false);
        ashOfWarSelectWindow.SetActive(false);

        showList.FirstOrDefault()?.GetComponent<Button>()?.Select();
    }

    // Switch Ash Of War Menu
    public void OpenSwitchAshOfWarMenu()
    {
        if (currentWeaponSlot == null || currentWeaponSlot.weaponItem == null)
            return;

        RefreshAshOfWarSelectWindow();
        ashOfWarSelectWindow.SetActive(true);
        PlayerUIManager.instance?.PlayMenuOpenSoundFX();
        choicePopUp.SetActive(false);
        ConfigureAshOfWarNavigation().Select();
    }

    // 保证导航在切换战灰选择菜单中正确工作
    private Button ConfigureAshOfWarNavigation()
    {
        var buttons = ashOfWarShowList.Select(slot => slot.GetComponent<Button>()).ToArray();
        int columns = ashOfWarSlotsParent.GetComponent<GridLayoutGroup>().constraintCount;
        int lastIndex = buttons.Length - 1;
        int lastRowStart = lastIndex < 0 ? 0 : lastIndex - lastIndex % columns;

        for (int i = 0; i < buttons.Length; i++)
        {
            int column = i % columns;
            var button = buttons[i];
            button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = column > 0 ? buttons[i - 1] : null,
                selectOnRight = column < columns - 1 && i < lastIndex ? buttons[i + 1] : null,
                selectOnUp = i >= columns ? buttons[i - columns] : null,
                selectOnDown = i < lastRowStart ? buttons[Mathf.Min(i + columns, lastIndex)] : cancel
            };
        }

        cancel.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = lastIndex >= 0 ? buttons[lastIndex] : null
        };

        return buttons.Length > 0 ? buttons[0] : cancel;
    }

    public void CloseSwitchAshOfWarMenu()
    {
        PlayerUIManager.instance?.PlayMenuCloseSoundFX();
        HideSwitchAshOfWarMenu();
    }

    public void HideSwitchAshOfWarMenu()
    {
        ashOfWarSelectWindow.SetActive(false);
        choicePopUp.SetActive(false);

        currentWeaponSlot?.GetComponent<Button>()?.Select();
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

    // Upgrade Weapon Menu
    public void OpenUpgradeWeaponMenu()
    {
        if (currentWeaponSlot == null || currentWeaponSlot.weaponItem == null)
            return;

        upgradeWeaponMenu.SetActive(true);
        PlayerUIManager.instance?.PlayMenuOpenSoundFX();
        choicePopUp.SetActive(false);
        ashOfWarSelectWindow.SetActive(false);
        SetUpgradeWeaponInfo(currentWeaponSlot.weaponItem);
        (confirmUpgradeButton.interactable ? confirmUpgradeButton : cancelUpgradeButton).Select();
    }

    public void CloseUpgradeWeaponMenu()
    {
        PlayerUIManager.instance?.PlayMenuCloseSoundFX();
        upgradeWeaponMenu.SetActive(false);
        choicePopUp.SetActive(false);
        ashOfWarSelectWindow.SetActive(false);
        showList.FirstOrDefault()?.GetComponent<Button>()?.Select();
    }

    // 修改武器升级信息
    public void SetUpgradeWeaponInfo(WeaponItem weapon)
    {
        if (weapon == null)
            return;

        // 设置升级之前的武器信息
        string weaponName = weapon.itemName;
        if (string.IsNullOrWhiteSpace(weaponName))
            weaponName = WorldItemDatabase.instance.GetWeaponByID(weapon.itemID)?.itemName ?? weapon.name;

        preNameText.text = FormatWeaponName(weaponName, weapon.weaponLevel);
        weaponIcon.sprite = weapon.itemIcon;

        var nextSettings = weapon.GetUpgradeSettings(weapon.weaponLevel + 1);

        preDamageValueText.text = FormatUpgradeDamage(weapon, weapon.weaponLevel);
        preScalingText1.text = FormatScalingLevel(weapon, weapon.weaponLevel, 1);
        preScalingText2.text = FormatScalingLevel(weapon, weapon.weaponLevel, 2);

        // 设置升级之后的武器信息
        postNameText.text = nextSettings != null ? FormatWeaponName(weaponName, nextSettings.targetWeaponLevel) : "N/A";
        postDamageValueText.text = nextSettings != null ? FormatUpgradeDamage(weapon, nextSettings.targetWeaponLevel) : string.Join("\n", Enumerable.Repeat("N/A", 14));
        postScalingText1.text = nextSettings != null ? FormatScalingLevel(weapon, nextSettings.targetWeaponLevel, 1) : "-\n-\n-";
        postScalingText2.text = nextSettings != null ? FormatScalingLevel(weapon, nextSettings.targetWeaponLevel, 2) : "-\n-\n-";

        // 设置升级所需的锻造石信息
        var requiredStone = nextSettings != null ? nextSettings.requiredSmithingStone : null;
        smithingStoneIcon.sprite = requiredStone != null ? requiredStone.itemIcon : null;
        smithingStoneIcon.enabled = requiredStone != null;
        smithingStoneAmountText.text = "";
        smithingStoneInfoText.text = nextSettings == null ? "No upgrade available" : "Upgrade material is not configured";
        smithingStoneInfoText.color = Color.white;

        // 检查玩家是否拥有足够的锻造石来升级武器
        bool canUpgrade = false;
        if (requiredStone != null && nextSettings.smithingStoneAmountRequirement > 0)
        {
            var player = NetworkManager.Singleton?.LocalClient?.PlayerObject?.GetComponent<PlayerManager>();
            int ownedAmount = player != null
                ? GetUpgradeStones(player, requiredStone).Sum(stone => stone.GetAmountOfItem(player))
                : 0;
            int requiredAmount = nextSettings.smithingStoneAmountRequirement;

            canUpgrade = ownedAmount >= requiredAmount;
            smithingStoneAmountText.text = $"{ownedAmount}/{requiredAmount}";
            smithingStoneInfoText.text = $"{requiredStone.itemName} x{requiredAmount}";
            smithingStoneInfoText.color = canUpgrade ? Color.white : Color.red;
        }

        // 设置升级后的武器信息的颜色
        var previewColor = nextSettings == null ? Color.white : (canUpgrade ? Color.green : Color.red);
        postNameText.color = previewColor;
        postDamageValueText.color = previewColor;
        postScalingText1.color = previewColor;
        postScalingText2.color = previewColor;

        confirmUpgradeButton.interactable = canUpgrade;
    }

    // 生成武器的名称
    internal static string FormatWeaponName(string weaponName, int level)
    {
        return level > 0 ? $"{weaponName} +{level}" : weaponName;
    }

    // 生成武器升级后的伤害信息
    private static string FormatUpgradeDamage(WeaponItem weapon, int level)
    {
        var (physical, magical, fire, holy, lightning) = weapon.GetDamageAtLevel(level);
        var guard = weapon.GetGuardAtLevel(level);
        string spell = weapon is CasterWeaponItem caster ? $"{caster.GetSpellDamageIncreaseAtLevel(level):+0%;-0%;0%}" : "—";

        return $"{physical}\n{magical}\n{fire}\n{holy}\n{lightning}\n{weapon.criticalDamage}\n{weapon.poiseDamage}\n{spell}\n" +
            $"{guard.physical:0.#}%\n{guard.magical:0.#}%\n{guard.fire:0.#}%\n{guard.holy:0.#}%\n{guard.lightning:0.#}%\n{guard.stamina:0.#}%";
    }

    private static Dictionary<ScalingLevel, string> scalingLevelToString = new Dictionary<ScalingLevel, string>{
        { ScalingLevel.None, "-" },
        { ScalingLevel.EScaling, "E" },
        { ScalingLevel.DScaling, "D" },
        { ScalingLevel.CScaling, "C" },
        { ScalingLevel.BScaling, "B" },
        { ScalingLevel.AScaling, "A" },
        { ScalingLevel.Scaling, "S" }
    };
    internal static string ScalingGrade(ScalingLevel level) => scalingLevelToString.GetValueOrDefault(level, "-");

    private static string FormatScalingLevel(WeaponItem weapon, int level, int type = 1)
    {
        var (STH, DEX, INT, FTH, ARC) = weapon.GetScalingAtLevel(level);
        return type switch
        {
            1 => $"{scalingLevelToString.GetValueOrDefault(STH, "-")}\n{scalingLevelToString.GetValueOrDefault(INT, "-")}\n{scalingLevelToString.GetValueOrDefault(ARC, "-")}",
            2 => $"{scalingLevelToString.GetValueOrDefault(DEX, "-")}\n{scalingLevelToString.GetValueOrDefault(FTH, "-")}\n-",
            _ => "-"
        };
    }

    public void ApplyUpgradeToCurrentWeapon()
    {
        var weapon = currentWeaponSlot != null ? currentWeaponSlot.weaponItem : null;
        var network = NetworkManager.Singleton;
        var player = network?.LocalClient?.PlayerObject?.GetComponent<PlayerManager>();
        if (!upgradeWeaponMenu.activeInHierarchy || weapon == null || player == null || !player.IsOwner)
            return;

        var inventory = player.playerInventoryManager;
        if (!inventory.characterInventory.Contains(weapon) &&
            System.Array.IndexOf(inventory.weaponsInRightHand, weapon) < 0 &&
            System.Array.IndexOf(inventory.weaponsInLeftHand, weapon) < 0)
            return;

        var nextSettings = weapon.GetUpgradeSettings(weapon.weaponLevel + 1);
        if (nextSettings == null || nextSettings.requiredSmithingStone == null || nextSettings.smithingStoneAmountRequirement <= 0)
        {
            SetUpgradeWeaponInfo(weapon);
            cancelUpgradeButton.Select();
            return;
        }

        var stones = GetUpgradeStones(player, nextSettings.requiredSmithingStone).ToArray();
        int remaining = nextSettings.smithingStoneAmountRequirement;
        if (stones.Sum(stone => stone.GetAmountOfItem(player)) < remaining)
        {
            SetUpgradeWeaponInfo(weapon);
            cancelUpgradeButton.Select();
            return;
        }

        foreach (var stone in stones)
        {
            int owned = stone.GetAmountOfItem(player);
            int used = Mathf.Min(owned, remaining);
            stone.SetAmountOfItem(player, owned - used);
            if (owned == used)
                inventory.RemoveItemFromInventory(stone);

            remaining -= used;
            if (remaining == 0)
                break;
        }

        weapon.weaponLevel = nextSettings.targetWeaponLevel;
        PlayerUIManager.instance.PlayConfirmSoundFX();
        player.playerEquipmentManager.RefreshUpgradedWeaponDamage(weapon);

        if (network.IsServer)
            WorldSaveGameManager.instance.SaveHostGame();
        else
            WorldSaveGameManager.instance.SaveInventory();

        SetUpgradeWeaponInfo(weapon);
        if (!confirmUpgradeButton.interactable)
            cancelUpgradeButton.Select();

        player.playerInventoryManager.RefreshInventory();
    }

    private static IEnumerable<SmithingStoneItem> GetUpgradeStones(PlayerManager player, SmithingStoneItem requiredStone)
    {
        return player.playerInventoryManager.characterInventory.OfType<SmithingStoneItem>()
            .Where(stone => stone != null && stone.isConsumable && stone.itemID == requiredStone.itemID);
    }
}
