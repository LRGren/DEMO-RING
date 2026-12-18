using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SocialPlatforms;
using UnityEngine.TextCore.Text;

public class PlayerNetworkManager : CharacterNetworkManager
{
    private PlayerManager player;

    internal enum AshOfWarHiddenHand : byte
    {
        None,
        Left,
        Right
    }

    private readonly NetworkVariable<AshOfWarHiddenHand> ashOfWarHiddenHand = new NetworkVariable<AshOfWarHiddenHand>(
        AshOfWarHiddenHand.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public bool IsRightWeaponHiddenForAshOfWar => ashOfWarHiddenHand.Value == AshOfWarHiddenHand.Right;
    public bool IsLeftWeaponHiddenForAshOfWar => ashOfWarHiddenHand.Value == AshOfWarHiddenHand.Left;

    public NetworkVariable<FixedString64Bytes> characterName = new NetworkVariable<FixedString64Bytes>("sereinjians", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Gold")]
    public NetworkVariable<int> currentGold = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Flasks")]
    public NetworkVariable<int> maxHealthFlasks = new NetworkVariable<int>(3, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> maxManaFlasks = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> remainingHealthFlasks = new NetworkVariable<int>(3, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> remainingManaFlasks = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isChugging = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Equipment")]
    public NetworkVariable<int> currentWeaponBeingUsed = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentRightHandWeaponID = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentLeftHandWeaponID = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentSpellID = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentQuickSlotItemID = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);


    public NetworkVariable<bool> isUsingRightHand = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isUsingLeftHand = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Spells")]
    public NetworkVariable<int> currentSpellInQuickSlotID = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentMaxSpellCapacity = new NetworkVariable<int>(2, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isChargingRightSpell = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isChargingLeftSpell = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Two Hand Weapon")]
    public NetworkVariable<bool> isTwoHandingWeapon = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isTwoHandingRightWeapon = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isTwoHandingLeftWeapon = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentWeaponBeingTwoHanded = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Armor")]
    public NetworkVariable<bool> isMale = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> headEquipmentID = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> bodyEquipmentID = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> handEquipmentID = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> legEquipmentID = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Projectiles")]
    public NetworkVariable<int> mainProjectileID = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> secondaryProjectileID = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> hasArrowNotched = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isHoldingArrow = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isAiming = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    protected override void Awake()
    {
        base.Awake();

        player = GetComponent<PlayerManager>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        ashOfWarHiddenHand.OnValueChanged += OnAshOfWarHiddenHandChanged;
        player.playerEquipmentManager.RefreshWeaponModelVisibility();
    }

    public override void OnNetworkDespawn()
    {
        ashOfWarHiddenHand.OnValueChanged -= OnAshOfWarHiddenHandChanged;
        base.OnNetworkDespawn();
    }

    public void HideOtherWeaponForAshOfWar(bool usingRightHand)
    {
        if (IsOwner && IsSpawned)
            ashOfWarHiddenHand.Value = usingRightHand ? AshOfWarHiddenHand.Left : AshOfWarHiddenHand.Right;
    }

    public void ClearAshOfWarWeaponHide()
    {
        if (IsOwner && IsSpawned)
            ashOfWarHiddenHand.Value = AshOfWarHiddenHand.None;
    }

    private void OnAshOfWarHiddenHandChanged(AshOfWarHiddenHand previousHand, AshOfWarHiddenHand hiddenHand)
    {
        player.playerEquipmentManager.RefreshWeaponModelVisibility();
    }

    // Network Item Animation Event
    public void NetworkItemAnimationEvent()
    {
        if (player.playerInventoryManager.currentQuickSlotItem is NetworkQuickSlotItem networkQuickSlotItem)
        {
            networkQuickSlotItem.PerformNetWorkBehavior(player);
        }
    }

    public void SetCharacterActionHand(bool rightHandedAction)
    {
        if (rightHandedAction)
        {
            isUsingLeftHand.Value = false;
            isUsingRightHand.Value = true;
        }
        else
        {
            isUsingLeftHand.Value = true;
            isUsingRightHand.Value = false;
        }
    }

    public void SetNewMaxHealthValue(int oldVitality, int newVitality)
    {
        maxHealth.Value = player.playerStatsManager.CalculateHealthBasedOnVitalityLevel(newVitality);
        PlayerUIManager.instance.playerUIHudManager.SetMaxHealthValue(maxHealth.Value);
        currentHealth.Value = maxHealth.Value;

    }

    public void SetNewMaxStaminaValue(int oldEndurance, int newEndurance)
    {
        maxStamina.Value = player.playerStatsManager.CalculateStaminaBasedOnEnduranceLevel(newEndurance);
        PlayerUIManager.instance.playerUIHudManager.SetMaxStaminaValue(maxStamina.Value);
        currentStamina.Value = maxStamina.Value;
    }

    public void SetNewMaxFocusValue(int oldMind, int newMind)
    {
        maxFocus.Value = player.playerStatsManager.CalculateFocusBasedOnMindLevel(newMind);
        PlayerUIManager.instance.playerUIHudManager.SetMaxFocusValue(maxFocus.Value);
        currentFocusPoints.Value = maxFocus.Value;
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
    public void PlayJumpSoundRpc()
    {
        if (player && player.characterSoundFXManager)
            player.characterSoundFXManager.PlayJumpSFX();
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
    public void PlayLandingSoundRpc(bool heavy)
    {
        if (player && player.characterSoundFXManager)
            player.characterSoundFXManager.PlayLandSFX(heavy);
    }

    public void UpdateCurrentGold(int newGoldAmount)
    {
        currentGold.Value = newGoldAmount;
    }

    public void SendGoldReward(int amount, bool bossReward = false, AICharacterManager criticalVictim = null)
    {
        if (!IsServer || !IsSpawned)
            return;

        // Keep the payout on the recipient so hiding the corpse cannot cancel it.
        if (amount > 0)
            StartCoroutine(GrantGoldAfterDeath(amount, bossReward, OwnerClientId, criticalVictim));
    }

    private IEnumerator GrantGoldAfterDeath(int amount, bool bossReward, ulong recipient, AICharacterManager criticalVictim)
    {
        // Critical damage lands before the victim transitions into the death animation.
        // Bound the wait in case the animator is culled or the event is skipped.
        float deadline = Time.time + 7f;
        while (criticalVictim && criticalVictim.IsSpawned && criticalVictim.isDead.Value &&
               criticalVictim.isActiveAndEnabled && criticalVictim.characterSoundFXManager &&
               !criticalVictim.characterSoundFXManager.DeathAnimationStarted && Time.time < deadline)
        {
            yield return null;
        }

        yield return new WaitForSeconds(1.5f);
        if (!IsSpawned || !IsServer || OwnerClientId != recipient)
            yield break;

        GrantGoldRewardRpc(amount, bossReward, RpcTarget.Single(recipient, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void GrantGoldRewardRpc(int amount, bool bossReward, RpcParams rpcParams = default)
    {
        if (!IsOwner)
            return;

        ApplyGoldChange(amount);
        if (bossReward && WorldSaveGameManager.instance)
            WorldSaveGameManager.instance.SaveLevelUp();
    }

    public bool TrySpendGold(int cost)
    {
        if (!IsOwner || !IsSpawned || cost <= 0 || currentGold.Value < cost)
            return false;

        ApplyGoldChange(-cost);
        return true;
    }

    private void ApplyGoldChange(int amount)
    {
        int previousGold = currentGold.Value;
        UpdateCurrentGold(previousGold + amount);
        var ui = PlayerUIManager.instance;
        if (ui && currentGold.Value != previousGold)
        {
            if (amount > 0 && ui.runeGainSFX)
                ui.PlayUISoundFX(ui.runeGainSFX);
            else
                ui.PlayRuinChangedSoundFX();
        }

        if (ui && ui.playerUIHudManager)
        {
            ui.playerUIHudManager.ShowGoldAdditionText(amount);
            ui.playerUIHudManager.UpdateGoldText(currentGold.Value, true);
        }
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void BeginMaleniaThrowRpc(NetworkObjectReference bossReference, uint sequence, Vector3 position, Quaternion rotation)
    {
        if (IsOwner && bossReference.TryGet(out NetworkObject boss, NetworkManager) &&
            boss.TryGetComponent(out AIMaleniaCharacterCombatManager combat))
            combat.BeginLocalGrab(player, sequence, position, rotation);
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void ApplyMaleniaThrowDamageRpc(NetworkObjectReference bossReference, uint sequence, int damage)
    {
        if (IsOwner && bossReference.TryGet(out NetworkObject boss, NetworkManager) &&
            boss.TryGetComponent(out AIMaleniaCharacterCombatManager combat))
            combat.ApplyLocalThrowDamage(player, sequence, damage);
    }

    // deadline
    public void ServerCheckForRespawn(bool old, bool isDead)
    {
        if (!isDead)
            return;

        if (!player.IsServer)
            return;

        var session = WorldGameSessionManager.instance;
        if (session == null)
            return;

        if (session.isRespawning)
            return;

        if (session.CheckAllPlayerIsDead())
        {
            session.isRespawning = true;

            // 所有玩家死亡，先播放死亡PopUp
            foreach (var player in session.players)
            {
                if (player != null && player.IsSpawned)
                    player.playerNetworkManager.ShowPartyWipePopupRpc();
            }

            session.StartCoroutine(session.ShowRespawnLoadingScreenAfterDelay());
        }
    }

    // Aiming
    public void OnIsAimingChanged(bool old, bool isAiming)
    {
        if (!isAiming)
        {
            PlayerCamera.instance.cameraObject.transform.localEulerAngles = Vector3.zero;

            PlayerCamera.instance.cameraObject.fieldOfView = 60f;
            PlayerCamera.instance.cameraObject.nearClipPlane = .3f;

            PlayerCamera.instance.cameraPivotTransform.localPosition = new Vector3(0, PlayerCamera.instance.aimingFollowCameraYPositionOffset, 0);

            PlayerUIManager.instance.playerUIHudManager.crosshair.SetActive(false);
        }
        else
        {
            PlayerCamera.instance.StopCameraHeightCoroutine();

            PlayerCamera.instance.gameObject.transform.eulerAngles = Vector3.zero;
            PlayerCamera.instance.cameraPivotTransform.localEulerAngles = Vector3.zero;

            PlayerCamera.instance.cameraObject.fieldOfView = 40f;
            PlayerCamera.instance.cameraObject.nearClipPlane = 1.3f;

            PlayerCamera.instance.cameraPivotTransform.transform.localPosition = Vector3.zero;

            PlayerUIManager.instance.playerUIHudManager.crosshair.SetActive(true);
        }
    }

    // Weapon
    public void OnCurrentRightHandWeaponIDChanged(int oldWeaponID, int newWeaponID)
    {
        if (player.IsOwner)
            return;

        WeaponItem definition = WorldItemDatabase.instance.GetWeaponByID(newWeaponID);

        if (definition == null)
            return;

        player.playerInventoryManager.currentRightHandWeapon =
            Instantiate(definition);

        player.playerEquipmentManager.LoadRightWeapon();
    }

    public void OnCurrentLeftHandWeaponIDChanged(int oldWeaponID, int newWeaponID)
    {
        if (player.IsOwner)
            return;

        WeaponItem definition = WorldItemDatabase.instance.GetWeaponByID(newWeaponID);

        if (definition == null)
            return;

        player.playerInventoryManager.currentLeftHandWeapon = Instantiate(definition);

        player.playerEquipmentManager.LoadLeftWeapon();
    }

    public void OnCurrentWeaponBedingUsedIDChanged(int oldWeaponID, int newWeaponID)
    {
        WeaponItem newWeapon = Instantiate(WorldItemDatabase.instance.GetWeaponByID(newWeaponID));
        player.playerCombatManager.currentWeaponBedingUsed = newWeapon;

        if (!IsOwner)
            return;

        if (player.playerCombatManager.currentWeaponBedingUsed != null)
            player.playerAnimatorManager.UpdateAnimatorController(player.playerCombatManager.currentWeaponBedingUsed.weaponAnimator);
    }


    // Spell
    public void OnCurrentMaxSpellCapacityChanged(int oldMaxSpellCapacity, int newMaxSpellCapacity)
    {
        if (player.IsOwner)
        {
            player.playerInventoryManager.UpdateMaxSpellCapacity(newMaxSpellCapacity);
        }
    }
    public void OnCurrentSpellIDChanged(int oldSpellID, int newSpellID)
    {
        var spell = newSpellID == -1 ? null : WorldItemDatabase.instance.GetSpellByID(newSpellID);
        player.playerInventoryManager.currentSpell = spell ? Instantiate(spell) : null;

        if (player.IsOwner)
            PlayerUIManager.instance.playerUIHudManager.SetSpellItemQuickSlotIcon(spell ? newSpellID : -1);
    }

    public void OnIsChargingRightSpellChanged(bool old, bool isCharging)
    {
        player.animator.SetBool("isChargingRightSpell", isChargingRightSpell.Value);
    }

    public void OnIsChargingLeftSpellChanged(bool old, bool isCharging)
    {
        player.animator.SetBool("isChargingLeftSpell", isChargingLeftSpell.Value);
    }

    // Quick Slot Item
    public void OnCurrentQuickSlotItemIDChanged(int oldQuickSlotItemID, int newQuickSlotItemID)
    {
        var inventory = player.playerInventoryManager;

        if (newQuickSlotItemID == -1)
        {
            inventory.currentQuickSlotItem = null;
        }
        else if (player.IsOwner)
        {
            int index = inventory.currentQuickSlotItemIndex;
            inventory.currentQuickSlotItem = (0 <= index && index < 9) ? inventory.quickSlotItemInventory[index] : null;
        }
        else
        {
            var tmp = WorldItemDatabase.instance.GetQuickSlotItemByID(newQuickSlotItemID);
            if (tmp != null)
                inventory.currentQuickSlotItem = Instantiate(tmp);
            else
                inventory.currentQuickSlotItem = null;
        }

        if (player.IsOwner)
        {
            PlayerUIManager.instance.playerUIHudManager.SetQuickSlotItemQuickSlotIcon(newQuickSlotItemID);
        }
    }
    public void OnIsChuggingChanged(bool old, bool isChugging)
    {
        player.animator.SetBool("isChuggingFlask", isChugging);
    }

    // Projectile
    public void OnMainProjectileIDChanged(int oldProjectileID, int newProjectileID)
    {
        if (newProjectileID == -1)
        {
            player.playerInventoryManager.mainProjectile = null;
            PlayerUIManager.instance.playerUIHudManager.SetMainProjectileItemQuickSlotIcon(null);
            return;
        }

        RangedProjectileItem projectileData = WorldItemDatabase.instance.GetProjectileByID(newProjectileID);

        if (projectileData == null)
            return;

        RangedProjectileItem newProjectile = Instantiate(projectileData);
        RangedProjectileItem currentProjectile = player.playerInventoryManager.mainProjectile;

        if (currentProjectile != null && currentProjectile.itemID == newProjectileID)
            newProjectile.SetAmmotAmount(currentProjectile.currentAmmoAmount);

        player.playerInventoryManager.mainProjectile = newProjectile;

        if (player.IsOwner)
        {
            // Debug.Log("SSS");
            PlayerUIManager.instance.playerUIHudManager.SetMainProjectileItemQuickSlotIcon(newProjectile);
        }
    }

    public void OnSecondaryProjectileIDChanged(int oldProjectileID, int newProjectileID)
    {
        if (newProjectileID == -1)
        {
            player.playerInventoryManager.secondaryProjectile = null;
            PlayerUIManager.instance.playerUIHudManager.SetSecondaryProjectileItemQuickSlotIcon(null);
            return;
        }

        RangedProjectileItem projectileData = WorldItemDatabase.instance.GetProjectileByID(newProjectileID);

        if (projectileData == null)
            return;

        RangedProjectileItem newProjectile = Instantiate(projectileData);
        RangedProjectileItem currentProjectile = player.playerInventoryManager.secondaryProjectile;

        if (currentProjectile != null && currentProjectile.itemID == newProjectileID)
            newProjectile.SetAmmotAmount(currentProjectile.currentAmmoAmount);

        player.playerInventoryManager.secondaryProjectile = newProjectile;

        if (player.IsOwner)
        {
            PlayerUIManager.instance.playerUIHudManager.SetSecondaryProjectileItemQuickSlotIcon(newProjectile);
        }
    }

    public void OnIsHoldingArrowChanged(bool old, bool isHoldingArrow)
    {
        player.animator.SetBool("isHoldingArrow", isHoldingArrow);
    }

    // Blocking
    public override void OnIsBlockingChanged(bool old, bool isBlocking)
    {
        base.OnIsBlockingChanged(old, isBlocking);

        if (IsOwner && isBlocking)
            RefreshBlockingAbsorption();
    }

    public WeaponItem GetBlockingWeapon()
    {
        var inventory = player.playerInventoryManager;
        return isTwoHandingWeapon.Value ? inventory.currentTwoHandedWeapon : inventory.currentLeftHandWeapon;
    }

    public void RefreshBlockingAbsorption()
    {
        var weapon = GetBlockingWeapon();
        var guard = weapon != null ? weapon.GetGuardAtLevel(weapon.weaponLevel) : default;

        var stats = player.playerStatsManager;
        stats.blockingPhysicalAbsorption = guard.physical;
        stats.blockingMagicalAbsorption = guard.magical;
        stats.blockingFireAbsorption = guard.fire;
        stats.blockingHolyAbsorption = guard.holy;
        stats.blockingLightningAbsorption = guard.lightning;
        stats.blockingStaminaAbsorption = guard.stamina;
    }

    // Two Hand Weapon
    public void OnIsTwoHandingWeaponChanged(bool old, bool isTwoHanding)
    {
        if (!isTwoHandingWeapon.Value)
        {
            if (IsOwner)
            {
                isTwoHandingRightWeapon.Value = false;
                isTwoHandingLeftWeapon.Value = false;
            }

            player.playerEffectsManager.RemoveStaticEffect(WorldCharacterEffectsManager.instance.twoHandingEffect.staticEffectID);
            player.playerEquipmentManager.UnTwoHandWeapon();
            PlayerUIManager.instance.playerUIHudManager.SetAshOfWarText();
        }
        else if (player.playerInventoryManager.currentTwoHandedWeapon?.isPairedWeapon != true)
        {
            player.playerEffectsManager.AddStaticEffect(WorldCharacterEffectsManager.instance.twoHandingEffect);
            player.playerEquipmentManager.RefreshUpgradedWeaponDamage(player.playerInventoryManager.currentTwoHandedWeapon);
        }

        player.animator.SetBool("isTwoHandWeapon", isTwoHandingWeapon.Value);
    }
    public void OnIsTwoHandingRightWeaponChanged(bool old, bool isTwoHanding)
    {
        if (!isTwoHandingRightWeapon.Value)
            return;

        player.playerInventoryManager.currentTwoHandedWeapon = player.playerInventoryManager.currentRightHandWeapon;
        if (IsOwner)
        {
            currentWeaponBeingTwoHanded.Value = currentRightHandWeaponID.Value;
            isTwoHandingWeapon.Value = true;
        }

        player.playerEquipmentManager.TwoHandRightWeapon();
        PlayerUIManager.instance.playerUIHudManager.SetAshOfWarText();
    }
    public void OnIsTwoHandingLeftWeaponChanged(bool old, bool isTwoHanding)
    {
        if (!isTwoHandingLeftWeapon.Value)
            return;

        player.playerInventoryManager.currentTwoHandedWeapon = player.playerInventoryManager.currentLeftHandWeapon;
        if (IsOwner)
        {
            currentWeaponBeingTwoHanded.Value = currentLeftHandWeaponID.Value;
            isTwoHandingWeapon.Value = true;
        }

        player.playerEquipmentManager.TwoHandLeftWeapon();
        PlayerUIManager.instance.playerUIHudManager.SetAshOfWarText();
    }

    // Armor
    public void OnHeadEquipmentIDChanged(int oldID, int newID)
    {
        if (IsOwner)
            return;

        HeadEquipmentItem equipment = WorldItemDatabase.instance.GetHeadEquipmentByID(headEquipmentID.Value);
        if (equipment != null)
        {
            player.playerEquipmentManager.LoadHeadEquipment(Instantiate(equipment));
        }
        else
        {
            player.playerEquipmentManager.LoadHeadEquipment(null);
        }

    }

    public void OnBodyEquipmentIDChanged(int oldID, int newID)
    {
        if (IsOwner)
            return;

        BodyEquipmentItem equipment = WorldItemDatabase.instance.GetBodyEquipmentByID(bodyEquipmentID.Value);
        if (equipment != null)
        {
            player.playerEquipmentManager.LoadBodyEquipment(Instantiate(equipment));
        }
        else
        {
            player.playerEquipmentManager.LoadBodyEquipment(null);
        }
    }

    public void OnHandEquipmentIDChanged(int oldID, int newID)
    {
        if (IsOwner)
            return;

        HandEquipmentItem equipment = WorldItemDatabase.instance.GetHandEquipmentByID(handEquipmentID.Value);
        if (equipment != null)
        {
            player.playerEquipmentManager.LoadHandEquipment(Instantiate(equipment));
        }
        else
        {
            player.playerEquipmentManager.LoadHandEquipment(null);
        }
    }

    public void OnLegEquipmentIDChanged(int oldID, int newID)
    {
        if (IsOwner)
            return;

        LegEquipmentItem equipment = WorldItemDatabase.instance.GetLegEquipmentByID(legEquipmentID.Value);
        if (equipment != null)
        {
            player.playerEquipmentManager.LoadLegEquipment(Instantiate(equipment));
        }
        else
        {
            player.playerEquipmentManager.LoadLegEquipment(null);
        }
    }

    // Body Type
    public void OnIsMaleChanged(bool old, bool isMale)
    {
        player.playerBodyManager.ToggleBodyType(isMale);
        player.playerEquipmentManager.EquipArmor();
    }

    // Rpc
    [ServerRpc]
    public void NotifyTheServerOfWeaponActionServerRpc(ulong clientID, int actionID, int weaponID)
    {
        if (IsServer)
        {
            NotifyTheClientsOfWeaponActionClientRpc(clientID, actionID, weaponID);
        }
    }

    [ClientRpc]
    private void NotifyTheClientsOfWeaponActionClientRpc(ulong clientID, int actionID, int weaponID)
    {
        //如果不是本地玩家执行的动作，那么其他玩家需要在客户端执行对应的动作
        if (clientID != NetworkManager.Singleton.LocalClientId)
        {
            PerformWeaponBasedAction(actionID, weaponID);
        }
    }

    private void PerformWeaponBasedAction(int actionID, int weaponID)
    {
        WeaponItemAction weaponAction = WorldActionManager.Instance.GetWeaponActionByID(actionID);

        if (weaponAction != null)
        {
            player.playerCombatManager.PerformWeaponBasedAction(weaponAction, WorldItemDatabase.instance.GetWeaponByID(weaponID));
        }
        else
        {
            Debug.LogError("CANNOT PLAY THE ACTION. No weapon action found for action ID: " + actionID);
        }
    }

    [ServerRpc]
    public void NotifyTheServerOfDrawnProjectileServerRpc(int projectileID)
    {
        if (IsServer)
        {
            NotifyTheClientsOfDrawnProjectileClientRpc(projectileID);
        }
    }

    [ClientRpc]
    private void NotifyTheClientsOfDrawnProjectileClientRpc(int projectileID)
    {
        // 如果弓有动画的话，在这里通过WeaponManager得到弓的动画并播放

        // 生成投掷物
        GameObject arrow = Instantiate(WorldItemDatabase.instance.GetProjectileByID(projectileID).drawProjectileModel, player.playerEquipmentManager.leftHandWeaponSlot.transform);
        arrow.transform.SetParent(player.playerEquipmentManager.leftHandWeaponSlot.transform);
        arrow.transform.localPosition = Vector3.zero;
        player.playerEffectsManager.activeProjectileFX = arrow;

        player.characterSoundFXManager.PlaySoundFX(WorldSoundFXManager.instance.ChooseRandomSFXFromArray(WorldSoundFXManager.instance.notchArrowSFX));
    }

    [ServerRpc]
    public void NotifyTheServerOfReleasedProjectileServerRpc(ulong clientID, int projectileID, float xPosition, float yPosition, float zPosition, float yRotation)
    {
        if (IsServer)
        {
            NotifyTheClientsOfReleasedProjectileClientRpc(clientID, projectileID, xPosition, yPosition, zPosition, yRotation);
        }
    }

    [ClientRpc]
    private void NotifyTheClientsOfReleasedProjectileClientRpc(ulong clientID, int projectileID, float xPosition, float yPosition, float zPosition, float yRotation)
    {
        if (clientID != NetworkManager.Singleton.LocalClientId)
        {
            PerformReleasedProjectileRpc(projectileID, xPosition, yPosition, zPosition, yRotation);
        }
    }

    private void PerformReleasedProjectileRpc(int projectileID, float xPosition, float yPosition, float zPosition, float yRotation)
    {
        RangedProjectileItem projectileToFire = null;
        if (WorldItemDatabase.instance.GetProjectileByID(projectileID) != null)
        {
            projectileToFire = Instantiate(WorldItemDatabase.instance.GetProjectileByID(projectileID));
        }

        if (projectileToFire == null)
            return;

        Transform projectileInstantiatePoint = player.playerCombatManager.lockOnTransform;
        GameObject liveProjectileGameObject = Instantiate(projectileToFire.releaseProjectileModel, projectileInstantiatePoint);
        RangedProjectileDamageCollider liveProjectileDamageCollider = liveProjectileGameObject.GetComponent<RangedProjectileDamageCollider>();
        Rigidbody liveProjectileRigidbody = liveProjectileDamageCollider.projectileRigidbody;

        // (TODO:) 伤害计算，距离衰减
        liveProjectileDamageCollider.physicalDamage = projectileToFire.physicalDamage;
        liveProjectileDamageCollider.characterShootingProjectile = player;

        // 三种发射方式
        if (player.playerNetworkManager.isAiming.Value)
        {
            // 瞄准
            // 3. 不锁定 瞄准
            liveProjectileGameObject.transform.LookAt(new Vector3(xPosition, yPosition, zPosition));
        }
        else
        {
            // 不瞄准
            // // 1. 锁定
            if (player.playerCombatManager.currentTarget != null)
            {
                liveProjectileGameObject.transform.rotation = Quaternion.LookRotation(player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position - liveProjectileGameObject.transform.position);
            }
            // 2. 不锁定 但是 不瞄准
            else
            {
                player.transform.rotation = Quaternion.Euler(player.transform.rotation.eulerAngles.x, yRotation, player.transform.rotation.eulerAngles.z);
                liveProjectileGameObject.transform.rotation = Quaternion.LookRotation(player.transform.forward);
            }
        }

        // 无视碰撞
        Collider[] collisions = player.GetComponentsInChildren<Collider>();
        List<Collider> collisionList = new List<Collider>(collisions);
        foreach (var col in collisions)
            collisionList.Add(col);

        foreach (var col in collisionList)
            Physics.IgnoreCollision(liveProjectileDamageCollider.damageCollider, col, true);

        // 减少箭矢数量
        //projectileToFire.currentAmmoAmount--;

        // 动量
        //liveProjectileRigidbody.mass = projectileToFire.ammoMass;

        liveProjectileRigidbody.AddForce(liveProjectileGameObject.transform.forward * projectileToFire.forwardVelocity);
        liveProjectileRigidbody.AddForce(liveProjectileGameObject.transform.up * projectileToFire.upwardVelocity);

        liveProjectileGameObject.transform.parent = null;
    }


    // Cancel All Attempted Actions (FX, Animations, etc.)
    [ClientRpc]
    public override void DestoryAllAttemptedActionsClientRpc()
    {
        // 不能调 base.DestoryAllAttemptedActionsClientRpc()，那是 [ClientRpc]，会再次发送 RPC 造成无限递归
        ClearAllAttemptedActionsFX();

        if (player.playerNetworkManager.hasArrowNotched.Value)
        {
            // 播放弓的动画

            // 播放射箭音效
            player.characterSoundFXManager.PlaySoundFX(WorldSoundFXManager.instance.ChooseRandomSFXFromArray(WorldSoundFXManager.instance.releaseArrowSFX));
        }

        if (player.IsOwner)
        {
            player.playerNetworkManager.hasArrowNotched.Value = false;
        }
    }

    // Hide Weapons
    [ServerRpc]
    public void HideWeaponsServerRpc()
    {
        if (IsServer)
        {
            HideWeaponsClientRpc();
        }
    }

    [ClientRpc]
    private void HideWeaponsClientRpc()
    {
        player.playerEquipmentManager.SetWeaponModelsVisible(false);
    }

    [ServerRpc]
    public void NotifyTheServerOfQuickSlotItemActionServerRpc(ulong clientID, int quickSlotItemID)
    {
        if (IsServer)
        {
            NotifyTheClientsOfQuickSlotItemActionClientRpc(clientID, quickSlotItemID);
        }
    }

    [ClientRpc]
    private void NotifyTheClientsOfQuickSlotItemActionClientRpc(ulong clientID, int quickSlotItemID)
    {
        if (clientID != NetworkManager.Singleton.LocalClientId)
        {
            QuickSlotItem quickSlotItem = WorldItemDatabase.instance.GetQuickSlotItemByID(quickSlotItemID);

            if (quickSlotItem != null)
                quickSlotItem.AttemptToUseItem(player);
        }
    }

    [ServerRpc]
    public void NotifyTheServerOfUnhideWeaponsServerRpc()
    {
        if (IsServer)
        {
            NotifyTheClientsOfUnhideWeaponsClientRpc();
        }
    }

    [ClientRpc]
    private void NotifyTheClientsOfUnhideWeaponsClientRpc()
    {
        player.playerEquipmentManager.SetWeaponModelsVisible(true);
    }


    [ServerRpc]
    public void NotifyTheServerOfStartedBeamServerRpc(ulong clientID, int spellID, Vector3 forward, bool isUsingRightHand)
    {
        if (IsServer)
        {
            NotifyTheClientsOfStartedBeamClientRpc(clientID, spellID, forward, isUsingRightHand);
        }
    }

    [ClientRpc]
    private void NotifyTheClientsOfStartedBeamClientRpc(ulong clientID, int spellID, Vector3 forward, bool isUsingRightHand)
    {
        if (clientID != NetworkManager.Singleton.LocalClientId)
        {
            // Handle the started beam on the client side
            HandleStartedBeam(spellID, forward, isUsingRightHand);
        }
    }

    private void HandleStartedBeam(int spellID, Vector3 forward, bool isUsingRightHand)
    {
        if (player.IsOwner)
            return;

        SpellItem spell = WorldItemDatabase.instance.GetSpellByID(spellID);
        if (spell != null && spell is ChannelingSpell channelingSpell)
        {
            channelingSpell.CreateBeamVisual(player, forward, isUsingRightHand);
        }
    }

    [ServerRpc]
    public void NotifyTheServerOfStoppedBeamServerRpc(ulong clientID, int spellID)
    {
        if (IsServer)
        {
            NotifyTheClientsOfStoppedBeamClientRpc(clientID, spellID);
        }
    }

    [ClientRpc]
    private void NotifyTheClientsOfStoppedBeamClientRpc(ulong clientID, int spellID)
    {
        if (clientID != NetworkManager.Singleton.LocalClientId)
        {
            HandleStoppedBeam(spellID);
        }
    }

    private void HandleStoppedBeam(int spellID)
    {
        if (player.IsOwner)
            return;

        if (!player.playerCombatManager.currentChannelingSpellManager)
            return;

        if (!player.playerCombatManager.currentChannelingSpellManager.channelingSpell)
            return;

        if (player.playerCombatManager.currentChannelingSpellManager.channelingSpell.itemID != spellID)
            return;

        player.playerCombatManager.currentChannelingSpellManager.channelingSpell.DestoryBeamVisual(player);
    }

    public void SendPersonalDrop(int itemId, Vector3 spwanPosition, int quantity = 0)
    {
        if (!IsServer || !IsSpawned)
            return;

        NotifyPersonalDropRpc(
            itemId,
            spwanPosition,
            quantity,
            RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
    }


    // 个人掉落
    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void NotifyPersonalDropRpc(int itemId, Vector3 spawnPosition, int quantity, RpcParams rpcParams = default)
    {
        // Debug.Log($"我收到了个人掉落，物品 ID：{itemId}");
        var item = WorldItemDatabase.instance.GetItemByID(itemId);
        if (item == null)
        {
            Debug.LogError($"物品 ID {itemId} 不存在于数据库中！");
            return;
        }

        var droppedItem = Instantiate(WorldItemDatabase.instance.characterDropPickUpItemPrefab);

        LocalCharacterDropItem localCharacterDropItem = droppedItem.GetComponent<LocalCharacterDropItem>();
        localCharacterDropItem.item = item;
        // Zero preserves the original prefab drop rules.
        localCharacterDropItem.itemCount = quantity;

        if (quantity <= 0 && item is QuickSlotItem quickSlotItem && quickSlotItem.isConsumable)
        {
            localCharacterDropItem.itemCount = Random.Range(5, 10);
        }
        else if (quantity <= 0 && item is RangedProjectileItem)
        {
            localCharacterDropItem.itemCount = Random.Range(10, 20);
        }

        droppedItem.transform.position = spawnPosition;
    }


    // 复活
    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void ShowPartyWipePopupRpc()
    {
        PlayerUIManager.instance.playerUIPopUpManager.SendYouDiedPopUp();
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void ShowRespawnLoadingScreenRpc()
    {
        PlayerUIManager.instance.playerUILoadingScreenManager.ActivateLoadingScreen();
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void RespawnAtRpc(Vector3 position, Quaternion rotation)
    {
        player.characterController.enabled = false;
        player.transform.SetPositionAndRotation(position, rotation);
        player.characterController.enabled = true;

        player.ReviveCharacter();
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void FinishRespawnRpc()
    {
        PlayerUIManager.instance.playerUILoadingScreenManager.DeactivateLoadingScreen(0f);
    }

    // Drop Item
    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    public void NotifyBossDefeatedRpc(string bossID, int itemID)
    {
        var save = WorldSaveGameManager.instance;
        bool alreadyDefeated = save.currentCharacterData.bossesDefeated.TryGetValue(bossID, out bool defeated) && defeated;

        if (!alreadyDefeated)
        {
            save.currentCharacterData.bossesDefeated[bossID] = true;

            var item = WorldItemDatabase.instance.GetItemByID(itemID);

            // Record the boss defeat even when its configured reward is a weapon.
            if (item != null && item is not WeaponItem)
            {
                player.playerInventoryManager.AddItemToInventory(item, 1);
                PlayerUIManager.instance.playerUIPopUpManager.SendItemPopUp(item, 1);
            }

            save.currentCharacterData.bossesAwakened[bossID] = true;
            save.currentCharacterData.bossesDefeated[bossID] = true;

            if (IsServer)
                save.SaveHostGame();
            else
                save.SaveInventory();
        }
    }
}
