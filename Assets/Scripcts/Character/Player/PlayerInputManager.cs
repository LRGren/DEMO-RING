using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using Unity.Netcode;

public class PlayerInputManager : MonoBehaviour
{
    public static PlayerInputManager instance;
    [HideInInspector] public PlayerManager player;

    //从玩家输入中获取数据
    //按照数据移动
    private PlayerControls playerControls;

    [Header("Camera Movement Inputs")]
    [SerializeField] private Vector2 cameraInput;
    public float cameraVerticalInput;
    public float cameraHorizontalInput;

    [Header("Lock On Inputs")]
    [SerializeField] private bool lock_On_Input = false;
    [SerializeField] private bool lockOn_Left_Input = false;
    [SerializeField] private bool lockOn_Right_Input = false;
    private Coroutine lockOnCoroutine;

    [Header("Player Movement Inputs")]
    [SerializeField] private Vector2 movementInput;
    public float verticalInput;
    public float horizontalInput;
    public float moveAmount;

    [Header("Player Action Inputs")]
    [SerializeField] private bool interaction_Input = false;
    [SerializeField] private bool dodge_Input = false;
    [SerializeField] private bool sprint_Input = false;
    [SerializeField] private bool jump_Input = false;
    [SerializeField] private bool use_Item_Input = false;

    [Header("Bumper Inputs")]
    [SerializeField] private bool RB_Input = false;
    [SerializeField] private bool hold_RB_Input = false;
    [SerializeField] private bool LB_Input = false;
    [SerializeField] private bool hold_LB_Input = false;

    [Header("Two Hand Weapon Inputs")]
    [SerializeField] private bool two_Hand_Input = false;
    [SerializeField] private bool two_Hand_Left_Input = false;
    [SerializeField] private bool two_Hand_Right_Input = false;

    [Header("Trigger Inputs")]
    [SerializeField] private bool RT_Input = false;
    [SerializeField] private bool hold_RT_Input = false;
    [SerializeField] private bool LT_Input = false;
    [SerializeField] private bool hold_LT_Input = false;

    [Header("D-pad Inputs")]
    [SerializeField] private bool switch_Right_Weapons_Input = false;
    [SerializeField] private bool switch_Leftt_Weapons_Input = false;
    [SerializeField] private bool switch_Quick_Slots_Items_Input = false;
    [SerializeField] private bool switch_Spell_Input = false;

    [Header("Qued Inputs")]
    private bool que_Input_Is_Active = false;
    [SerializeField] private float default_Que_Input_Timer = 0.35f;
    [SerializeField] private float que_Input_Timer = 0f;
    [SerializeField] private bool que_RB_Input = false;
    [SerializeField] private bool que_LB_Input = false;
    [SerializeField] private bool que_RT_Input = false;
    [SerializeField] private bool que_LT_Input = false;
    [SerializeField] private bool que_Dodge_Input = false;
    [SerializeField] private Vector3 queuedRollDirection;

    [Header("UI Inputs")]
    [SerializeField] private bool openCharacterMenuInput = false;

    [Header("Other Check")]
    public bool isChannelingSpell_Right = false;
    public bool isChannelingSpell_Left = false;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);

        SceneManager.activeSceneChanged += OnSceneChange;

        instance.enabled = false;

        if (playerControls != null)
        {
            playerControls.Disable();
        }
    }

    private void OnSceneChange(Scene oldScene, Scene newScene)
    {
        //加载场景的时候应该启用player controls
        if (newScene.buildIndex == WorldSaveGameManager.instance.GetWorldSceneIndex())
        {
            instance.enabled = true;
            if (playerControls != null)
            {
                playerControls.Enable();
            }
        }
        //否则应该实在菜单界面，应该禁用
        else
        {
            instance.enabled = false;
        }
    }

    private void OnEnable()
    {
        if (playerControls == null)
        {
            playerControls = new PlayerControls();

            //Camera Movement
            playerControls.PlayerCamera.Movement.performed += i => cameraInput = i.ReadValue<Vector2>();

            //Base Movement
            playerControls.PlayerMovement.Movement.performed += i => movementInput = i.ReadValue<Vector2>();

            playerControls.PlayerActions.Dodge.performed += i => dodge_Input = true;
            playerControls.PlayerActions.Jump.performed += i => jump_Input = true;

            playerControls.PlayerActions.Sprint.performed += i => sprint_Input = true;
            playerControls.PlayerActions.Sprint.canceled += i => sprint_Input = false;

            //Bumpers
            playerControls.PlayerActions.RB.started += i => RB_Input = true;

            playerControls.PlayerActions.LBShield.performed += i => LB_Input = true;
            playerControls.PlayerActions.LBShield.canceled += i => player.playerNetworkManager.isBlocking.Value = false;
            playerControls.PlayerActions.LBShield.canceled += i => player.playerNetworkManager.isAiming.Value = false;

            playerControls.PlayerActions.HoldRB.performed += i => hold_RB_Input = true;
            playerControls.PlayerActions.HoldRB.canceled += i => hold_RB_Input = false;

            playerControls.PlayerActions.HoldLB.performed += i => hold_LB_Input = true;
            playerControls.PlayerActions.HoldLB.canceled += i => hold_LB_Input = false;

            //Two Hand Weapon
            playerControls.PlayerActions.TwoHandWeapon.performed += i => two_Hand_Input = true;
            playerControls.PlayerActions.TwoHandWeapon.canceled += i => two_Hand_Input = false;

            playerControls.PlayerActions.TwoHandLeftWeapon.performed += i => two_Hand_Left_Input = true;
            playerControls.PlayerActions.TwoHandLeftWeapon.canceled += i => two_Hand_Left_Input = false;

            playerControls.PlayerActions.TwoHandRightWeapon.performed += i => two_Hand_Right_Input = true;
            playerControls.PlayerActions.TwoHandRightWeapon.canceled += i => two_Hand_Right_Input = false;

            //Triggers
            playerControls.PlayerActions.RT.started += i => RT_Input = true;
            playerControls.PlayerActions.HoldRT.performed += i => hold_RT_Input = true;
            playerControls.PlayerActions.HoldRT.canceled += i => hold_RT_Input = false;

            playerControls.PlayerActions.LT.started += i => LT_Input = true;
            playerControls.PlayerActions.HoldLT.performed += i => hold_LT_Input = true;
            playerControls.PlayerActions.HoldLT.canceled += i => hold_LT_Input = false;

            //Lock On
            playerControls.PlayerActions.LockOn.performed += i => lock_On_Input = true;
            playerControls.PlayerActions.SeekLeftLockOnTarget.performed += i => lockOn_Left_Input = true;
            playerControls.PlayerActions.SeekRightLockOnTarget.performed += i => lockOn_Right_Input = true;

            //D-Pad
            playerControls.PlayerActions.SwitchRightWeapon.performed += i => switch_Right_Weapons_Input = true;
            playerControls.PlayerActions.SwitchLeftWeapon.performed += i => switch_Leftt_Weapons_Input = true;
            playerControls.PlayerActions.SwitchQuickSlotsItem.performed += i => switch_Quick_Slots_Items_Input = true;
            playerControls.PlayerActions.SwitchSpell.performed += i => switch_Spell_Input = true;

            //Que Inputs
            playerControls.PlayerActions.QueRB.performed += i => QueInput(ref que_RB_Input);
            playerControls.PlayerActions.QueLB.performed += i => QueInput(ref que_LB_Input);
            playerControls.PlayerActions.QueRT.performed += i => QueInput(ref que_RT_Input);

            //Interaction
            playerControls.PlayerActions.Interaction.performed += i => interaction_Input = true;
            playerControls.PlayerActions.X.performed += i => use_Item_Input = true;

            //UI Inputs
            playerControls.UI.Start.performed += i => openCharacterMenuInput = true;

            // Other Check
            playerControls.PlayerActions.RBChanneling.performed += i => isChannelingSpell_Right = true;
            playerControls.PlayerActions.RBChanneling.canceled += i => isChannelingSpell_Right = false;
            playerControls.PlayerActions.LBChanneling.performed += i => isChannelingSpell_Left = true;
            playerControls.PlayerActions.LBChanneling.canceled += i => isChannelingSpell_Left = false;

        }

        playerControls.Enable();
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnSceneChange;
    }

    public void OnApplicationFocus(bool focus)
    {
        if (focus)
        {
            playerControls.Enable();
        }
        else
        {
            playerControls.Disable();
        }
    }

    private void Update()
    {
        HandleAllInputs();
    }

    private void HandleAllInputs()
    {
        if (player == null)
            return;
        HandleUseItemInput();

        HandleTwoHandWeaponInput();

        HandlePlayerMovementInput();
        HandleCameraMovementInput();

        HandleLockOnInput();
        HandleLockOnSwitchTargetInput();

        HandleDodgeInput();
        HandleSprintInput();
        HandleJumpInput();

        HandleRBInput();
        HandleHoldRBInput();
        HandleLBInput();
        HandleHoldLBInput();
        HandleRTInput();
        HandleHoldRTInput();
        HandleHoldLTInput();
        HandleLTInput();

        HandleSwitchRightWeaponsInput();
        HandleSwitchLeftWeaponsInput();
        HandleSwitchQuickSlotsItemsInput();
        HandleSwitchSpellInput();

        HandleInteractionInput();

        HandleQueInput();

        // UI
        HandleCharacterMenuInput();
    }

    private void HandleUseItemInput()
    {
        if (use_Item_Input)
        {
            use_Item_Input = false;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            if (player.playerInventoryManager.currentQuickSlotItem == null)
            {
                return;
            }

            var item = player.playerInventoryManager.currentQuickSlotItem;
            item.AttemptToUseItem(player);

            if (item is NetworkQuickSlotItem)
                return;

            player.playerNetworkManager.NotifyTheServerOfQuickSlotItemActionServerRpc(NetworkManager.Singleton.LocalClientId, player.playerInventoryManager.currentQuickSlotItem.itemID);
        }
    }

    private void HandleTwoHandWeaponInput()
    {
        if (two_Hand_Input)
        {
            RB_Input = false;
            LB_Input = false;
        }
        else
        {
            two_Hand_Right_Input = false;
            two_Hand_Left_Input = false;
            return;
        }

        if (two_Hand_Right_Input)
        {
            //RB
            RB_Input = false;

            player.playerNetworkManager.isBlocking.Value = false;

            two_Hand_Right_Input = false;

            if (player.playerNetworkManager.isTwoHandingWeapon.Value)
            {
                player.playerNetworkManager.isTwoHandingWeapon.Value = false;
                return;
            }
            else
            {
                player.playerNetworkManager.isTwoHandingRightWeapon.Value = true;
                return;
            }
        }
        else if (two_Hand_Left_Input)
        {
            //LB
            LB_Input = false;

            player.playerNetworkManager.isBlocking.Value = false;

            two_Hand_Left_Input = false;

            if (player.playerNetworkManager.isTwoHandingWeapon.Value)
            {
                player.playerNetworkManager.isTwoHandingWeapon.Value = false;
                return;
            }
            else
            {
                player.playerNetworkManager.isTwoHandingLeftWeapon.Value = true;
                return;
            }
        }
    }

    private void HandleLockOnInput()
    {
        if (player.playerNetworkManager.isAiming.Value)
        {
            lock_On_Input = false;
            return;
        }

        //时刻检测锁定状态，如果有目标死亡，取消锁定
        if (player.playerNetworkManager.isLockOn.Value)
        {

            //如果没有目标，取消锁定
            if (player.playerCombatManager.currentTarget == null)
                return;

            if (player.playerCombatManager.currentTarget.isDead.Value)
            {
                player.playerNetworkManager.isLockOn.Value = false;

                //尝试寻找新的目标
                if (lockOnCoroutine != null)
                    StopCoroutine(lockOnCoroutine);

                lockOnCoroutine = StartCoroutine(PlayerCamera.instance.WaitThenFindNewTarget());
            }

        }

        if (lock_On_Input)
        {
            lock_On_Input = false;


            if (player.playerNetworkManager.isLockOn.Value)
            {

                //如果有目标，取消锁定
                PlayerCamera.instance.ClearLockOnTargets();

                player.playerNetworkManager.isLockOn.Value = false;
            }
            else
            {
                //如果没有目标，尝试锁定
                PlayerCamera.instance.HandleLocatingLockOnTargets();

                if (PlayerCamera.instance.nearestLockOnTarget != null)
                {
                    player.playerCombatManager.SetTarget(PlayerCamera.instance.nearestLockOnTarget);

                    player.playerNetworkManager.isLockOn.Value = true;
                }

            }
        }
    }

    private void HandleLockOnSwitchTargetInput()
    {
        if (lockOn_Left_Input)
        {
            lockOn_Left_Input = false;

            if (player.playerNetworkManager.isLockOn.Value)
            {
                //Debug.Log("Switching Left Lock On Target");
                PlayerCamera.instance.HandleLocatingLockOnTargets();
                if (PlayerCamera.instance.leftLockOnTarget != null)
                {
                    player.playerCombatManager.SetTarget(PlayerCamera.instance.leftLockOnTarget);
                }
            }
        }

        if (lockOn_Right_Input)
        {
            lockOn_Right_Input = false;

            if (player.playerNetworkManager.isLockOn.Value)
            {
                //Debug.Log("Switching Right Lock On Target");

                PlayerCamera.instance.HandleLocatingLockOnTargets();

                if (PlayerCamera.instance.rightLockOnTarget != null)
                {
                    player.playerCombatManager.SetTarget(PlayerCamera.instance.rightLockOnTarget);
                }
            }
        }
    }

    private void HandlePlayerMovementInput()
    {
        verticalInput = movementInput.y;
        horizontalInput = movementInput.x;

        moveAmount = Mathf.Clamp01
            (Mathf.Abs(verticalInput) + Mathf.Abs(horizontalInput));

        if (moveAmount > 0 && moveAmount <= 0.5f)
        {
            moveAmount = 0.5f;
        }
        else if (moveAmount <= 1f && moveAmount > 0.5f)
        {
            moveAmount = 1f;
        }

        if (player == null)
            return;

        if (moveAmount != 0)
        {
            player.playerNetworkManager.isMoving.Value = true;

        }
        else
        {
            player.playerNetworkManager.isMoving.Value = false;
        }

        if (!player.playerLocomotionManager.canRun)
        {
            if (moveAmount > 0.5f)
            {
                moveAmount = 0.5f;
            }

            if (verticalInput > 0.5f)
            {
                verticalInput = 0.5f;
            }

            if (horizontalInput > 0.5f)
            {
                horizontalInput = 0.5f;
            }
        }

        if (player.playerNetworkManager.isLockOn.Value && !player.playerNetworkManager.isSprinting.Value)
        {
            player.playerAnimatorManager.UpdateAnimatorMovementParameters(horizontalInput, verticalInput, player.playerNetworkManager.isSprinting.Value);
            return;
        }

        if (player.playerNetworkManager.isAiming.Value)
        {
            player.playerAnimatorManager.UpdateAnimatorMovementParameters(horizontalInput, verticalInput, player.playerNetworkManager.isSprinting.Value);
            return;
        }

        //未锁定时只需要前进的动作 或者疾跑
        player.playerAnimatorManager.UpdateAnimatorMovementParameters(0, moveAmount, player.playerNetworkManager.isSprinting.Value);
    }

    private void HandleCameraMovementInput()
    {
        cameraVerticalInput = cameraInput.y/* + cameraMouseInput.y * 0.2f*/;
        cameraHorizontalInput = cameraInput.x/* + cameraMouseInput.x * 0.2f*/;
    }

    private void HandleDodgeInput()
    {
        if (!dodge_Input)
            return;

        dodge_Input = false;
        que_Dodge_Input = false;

        if (player.isDead.Value || PlayerUIManager.instance.menuWindowIsOpen)
            return;

        var locomotion = player.playerLocomotionManager;
        Vector3 direction = locomotion.GetRollDirection();
        if (locomotion.AttemptToPerformDodge(direction))
            return;

        // 只缓存当前翻滚期间的下一次翻滚输入。
        if (direction != Vector3.zero && locomotion.CanBufferRoll() &&
            player.playerNetworkManager.currentStamina.Value > 0)
        {
            QueInput(ref que_Dodge_Input);
            queuedRollDirection = direction;
        }
    }

    private void HandleSprintInput()
    {

        if (sprint_Input)
        {
            player.playerLocomotionManager.HandleSprinting();
        }
        else
        {
            player.playerNetworkManager.isSprinting.Value = false;
        }
    }

    private void HandleJumpInput()
    {
        if (jump_Input)
        {
            jump_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            //有UI，不反应
            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            //尝试跳跃
            player.playerLocomotionManager.AttemptToPerformJump();
        }
    }

    // Bumpers And Trigger Inputs
    private void HandleRBInput()
    {
        if (two_Hand_Input)
        {
            RB_Input = false;
            return;
        }

        if (RB_Input)
        {
            RB_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            //如果有UI，不反应
            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            if (player.playerCombatManager.canPerformSquareOffTypeAshOfWar)
            {
                if (player.playerInventoryManager.GetCurrentUsingWeapon().ashOfWar_Action is SquareOffAshOfWar squareOffAshOfWar
                    && player.playerCombatManager.canPerformSquareOffTypeAshOfWar)
                {
                    player.playerCombatManager.currentAttackType = AttackType.SquareOffLightAttack01;
                    squareOffAshOfWar.PlayAttackAnimationBasedOnAttackType(player);
                    player.playerCombatManager.canPerformSquareOffTypeAshOfWar = false;
                    return;
                }
            }


            if (!player.playerNetworkManager.isTwoHandingWeapon.Value)
            {
                player.playerNetworkManager.SetCharacterActionHand(true);
                player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentRightHandWeapon.oh_RB_Action, player.playerInventoryManager.currentRightHandWeapon);
            }
            else
            {
                if (player.playerNetworkManager.isTwoHandingRightWeapon.Value)
                {
                    player.playerNetworkManager.SetCharacterActionHand(true);
                    player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentRightHandWeapon.oh_RB_Action, player.playerInventoryManager.currentRightHandWeapon);
                }
                else
                {
                    player.playerNetworkManager.SetCharacterActionHand(false);
                    player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentLeftHandWeapon.oh_RB_Action, player.playerInventoryManager.currentLeftHandWeapon);
                }
            }
        }

    }

    private void HandleHoldRBInput()
    {
        if (player.playerCombatManager.isUsingItem)
            return;
        player.playerNetworkManager.isChargingRightSpell.Value = hold_RB_Input;
        player.playerNetworkManager.isHoldingArrow.Value = hold_RB_Input;
    }

    private void HandleLBInput()
    {
        if (two_Hand_Input)
        {
            LB_Input = false;
            return;
        }

        if (LB_Input)
        {
            LB_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;
            if (PlayerUIManager.instance.menuWindowIsOpen)
                return;

            if (player.playerNetworkManager.isTwoHandingWeapon.Value)
            {
                player.playerNetworkManager.SetCharacterActionHand(player.playerNetworkManager.isTwoHandingRightWeapon.Value);
                player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentTwoHandedWeapon.oh_LB_Block_Action, player.playerInventoryManager.currentTwoHandedWeapon);
            }
            else
            {
                var rightWeapon = player.playerInventoryManager.currentRightHandWeapon;
                var leftWeapon = player.playerInventoryManager.currentLeftHandWeapon;

                bool canDualWield =
                    rightWeapon is MeleeWeaponItem &&
                    leftWeapon is MeleeWeaponItem &&
                    rightWeapon.weaponType == WeaponType.Weapon &&
                    leftWeapon.weaponType == WeaponType.Weapon &&
                    rightWeapon.dualWieldGroup != DualWieldGroup.None &&
                    rightWeapon.dualWieldGroup == leftWeapon.dualWieldGroup;
                if (canDualWield)
                {
                    if (player.playerInventoryManager.currentLeftHandWeapon.oh_LB_Attack_Action is OffHandLightAttackWeaponItemAction offHandLightAttackAction)
                    {
                        player.playerNetworkManager.SetCharacterActionHand(false);
                        offHandLightAttackAction.AttemptToPerformDualWieldingAction(player, player.playerInventoryManager.currentLeftHandWeapon, true);
                    }
                    return;
                }


                if (player.playerInventoryManager.currentLeftHandWeapon != null && player.playerInventoryManager.currentLeftHandWeapon.oh_LB_Attack_Action != null)
                {
                    player.playerNetworkManager.SetCharacterActionHand(false);
                    player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentLeftHandWeapon.oh_LB_Attack_Action, player.playerInventoryManager.currentLeftHandWeapon);
                }
                else
                {
                    player.playerNetworkManager.SetCharacterActionHand(true);
                    if (!playerControls.PlayerActions.LBShield.IsPressed())
                        return;
                    player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentRightHandWeapon.oh_LB_Block_Action, player.playerInventoryManager.currentRightHandWeapon);
                }
            }


        }

    }

    private void HandleHoldLBInput()
    {
        if (player.playerCombatManager.isUsingItem)
            return;
        player.playerNetworkManager.isChargingLeftSpell.Value = hold_LB_Input;
    }

    private void HandleRTInput()
    {
        if (two_Hand_Input)
        {
            RT_Input = false;
            return;
        }

        if (RT_Input)
        {
            RT_Input = false;
            //如果有UI，不反应

            if (player.playerCombatManager.isUsingItem)
                return;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            if (player.playerCombatManager.canPerformSquareOffTypeAshOfWar)
            {
                if (player.playerInventoryManager.GetCurrentUsingWeapon().ashOfWar_Action is SquareOffAshOfWar squareOffAshOfWar
                    && player.playerCombatManager.canPerformSquareOffTypeAshOfWar)
                {
                    player.playerCombatManager.currentAttackType = AttackType.SquareOffHeavyAttack01;
                    squareOffAshOfWar.PlayAttackAnimationBasedOnAttackType(player);
                    player.playerCombatManager.canPerformSquareOffTypeAshOfWar = false;
                    return;
                }
            }

            if (player.playerNetworkManager.isTwoHandingWeapon.Value)
            {
                if (player.playerNetworkManager.isTwoHandingRightWeapon.Value)
                {
                    player.playerNetworkManager.SetCharacterActionHand(true);
                    player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentRightHandWeapon.oh_RT_Action, player.playerInventoryManager.currentRightHandWeapon);
                }
                else
                {
                    player.playerNetworkManager.SetCharacterActionHand(false);
                    player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentLeftHandWeapon.oh_RT_Action, player.playerInventoryManager.currentLeftHandWeapon);
                }
            }
            else
            {
                player.playerNetworkManager.SetCharacterActionHand(true);
                player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentRightHandWeapon.oh_RT_Action, player.playerInventoryManager.currentRightHandWeapon);
            }
        }

    }

    private void HandleHoldRTInput()
    {
        var network = player.playerNetworkManager;
        bool rtUsesLeftHand = network.isTwoHandingWeapon.Value && network.isTwoHandingLeftWeapon.Value;
        bool usingRTHand = rtUsesLeftHand ? network.isUsingLeftHand.Value : network.isUsingRightHand.Value;

        network.isChargingAttack.Value = hold_RT_Input
            && player.isPerformingAction
            && usingRTHand
            && !player.playerCombatManager.isUsingItem;
    }

    private void HandleHoldLTInput()
    {
        var network = player.playerNetworkManager;
        bool ltUsesLeftHand = network.isTwoHandingWeapon.Value && network.isTwoHandingLeftWeapon.Value;
        bool usingLTHand = ltUsesLeftHand ? network.isUsingLeftHand.Value : network.isUsingRightHand.Value;

        network.isHoldingAshOfWar.Value = hold_LT_Input
            && player.isPerformingAction
            && usingLTHand
            && !player.playerCombatManager.isUsingItem;
    }

    private void HandleLTInput()
    {
        if (!LT_Input)
            return;

        LT_Input = false;
        que_LT_Input = false;
        if (player.isDead.Value || player.playerCombatManager.isUsingItem ||
            PlayerUIManager.instance.menuWindowIsOpen || two_Hand_Input)
            return;

        if (!TryPerformAshOfWar() && player.isPerformingAction)
            QueInput(ref que_LT_Input);
    }

    private bool TryPerformAshOfWar()
    {
        var combat = player.playerCombatManager;
        var weapon = combat.ReadOnly_SelectWeaponToPerformAshOfWar();
        var ashOfWar = weapon != null ? weapon.ashOfWar_Action : null;
        if (ashOfWar == null || !ashOfWar.CanIUseThisAbility(player))
            return false;

        combat.SelectWeaponToPerformAshOfWar();
        ashOfWar.AttemptToPerformAction(player);

        var network = player.playerNetworkManager;
        if (ashOfWar is ParryAshOfWar)
            network.ClearAshOfWarWeaponHide();
        else
            network.HideOtherWeaponForAshOfWar(network.isUsingRightHand.Value);

        return true;
    }

    private void HandleSwitchRightWeaponsInput()
    {
        if (switch_Right_Weapons_Input)
        {
            switch_Right_Weapons_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            if (player.playerNetworkManager.isTwoHandingWeapon.Value)
            {
                player.playerNetworkManager.isTwoHandingWeapon.Value = false;
            }

            player.playerEquipmentManager.SwitchRightWeapon();
        }
    }
    private void HandleSwitchLeftWeaponsInput()
    {
        if (switch_Leftt_Weapons_Input)
        {
            switch_Leftt_Weapons_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            if (player.playerNetworkManager.isTwoHandingWeapon.Value)
            {
                player.playerNetworkManager.isTwoHandingWeapon.Value = false;
            }

            player.playerEquipmentManager.SwitchLeftWeapon();
        }
    }

    private void HandleSwitchQuickSlotsItemsInput()
    {
        if (switch_Quick_Slots_Items_Input)
        {
            switch_Quick_Slots_Items_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            player.playerEquipmentManager.SwitchQuickSlotsItems();
        }
    }

    public void HandleSwitchSpellInput()
    {
        if (switch_Spell_Input)
        {
            switch_Spell_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            player.playerEquipmentManager.SwitchSpells();
        }
    }

    private void HandleInteractionInput()
    {
        if (interaction_Input)
        {
            interaction_Input = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                return;
            }

            player.playerInteractionManager.Interact();
        }
    }

    private void QueInput(ref bool quedInput)
    {
        que_RB_Input = false;
        que_LB_Input = false;
        que_RT_Input = false;
        que_LT_Input = false;
        que_Dodge_Input = false;

        if (two_Hand_Input || PlayerUIManager.instance.menuWindowIsOpen)
            return;

        if (player.isPerformingAction || !player.playerNetworkManager.isJumping.Value)
        {
            que_Input_Is_Active = true;
            que_Input_Timer = default_Que_Input_Timer;
            quedInput = true;
        }
    }


    private void ProcessQueInput()
    {
        if (player.isDead.Value || PlayerUIManager.instance.menuWindowIsOpen)
        {
            que_Dodge_Input = false;
            que_LT_Input = false;
            return;
        }

        if (que_LT_Input && (two_Hand_Input || player.playerCombatManager.isUsingItem))
            que_LT_Input = false;

        if (que_LT_Input && que_Input_Timer > 0f && TryPerformAshOfWar())
            que_LT_Input = false;

        if (que_Dodge_Input && que_Input_Timer > 0f)
        {
            var locomotion = player.playerLocomotionManager;
            if (player.playerNetworkManager.isAttacking.Value ||
                (player.isPerformingAction && !locomotion.CanBufferRoll()))
            {
                que_Dodge_Input = false;
            }
            else
            {
                Vector3 direction = locomotion.GetRollDirection();
                if (direction == Vector3.zero)
                    direction = queuedRollDirection;

                if (locomotion.AttemptToPerformDodge(direction))
                {
                    que_Dodge_Input = false;
                    que_Input_Is_Active = false;
                    que_Input_Timer = 0f;
                }
            }
        }

        if (que_LB_Input)
            LB_Input = true;

        if (que_RB_Input)
            RB_Input = true;

        if (que_RT_Input)
            RT_Input = true;
    }

    private void HandleQueInput()
    {
        if (que_Input_Is_Active)
        {
            if (que_Input_Timer > 0)
            {
                que_Input_Timer -= Time.deltaTime;
                ProcessQueInput();
            }
            else
            {
                que_Input_Is_Active = false;
                que_Input_Timer = 0;

                //Reset all queued inputs to false after the que input timer has expired
                que_RB_Input = false;
                que_LB_Input = false;
                que_RT_Input = false;
                que_LT_Input = false;
                que_Dodge_Input = false;
            }
        }
    }

    private void HandleCharacterMenuInput()
    {
        //手柄 Start：打开与关闭都参与
        if (openCharacterMenuInput)
        {
            openCharacterMenuInput = false;

            if (player.playerCombatManager.isUsingItem)
                return;

            if (PlayerUIManager.instance.menuWindowIsOpen)
            {
                //已打开 → 关闭
                PlayerUIManager.instance.CloseAllWindows();
            }
            else
            {
                //未打开 → 打开（顺手清掉可能残留的弹窗）
                PlayerUIManager.instance.playerUIPopUpManager.CloseAllPopUps();
                PlayerUIManager.instance.playerUICharacterMenuManager.OpenCharacterMenu();
            }
        }
    }

}
