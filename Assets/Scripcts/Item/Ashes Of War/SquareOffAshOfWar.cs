using UnityEngine;

[CreateAssetMenu(menuName = "Items/Ash Of War/Square Off")]
public class SquareOffAshOfWar : AshOfWar
{
    public int lightAttack_focusPointsCost = 20;
    public int heavyAttack_focusPointsCost = 30;
    public int lightAttack_staminaCost = 20;
    public int heavyAttack_staminaCost = 30;

    public string lightAttackAnimation = "Square_Off_Light_Attack_01";
    public string heavyAttackAnimation = "Square_Off_Heavy_Attack_01";

    public override void AttemptToPerformAction(PlayerManager playerPerformingAction)
    {
        base.AttemptToPerformAction(playerPerformingAction);

        if (!CanIUseThisAbility(playerPerformingAction))
            return;

        playerPerformingAction.playerAnimatorManager.PlayerTargetActionAnimationInstantly("Square_Off_Start_01", true, true, true, true, false, true);
    }

    public override bool CanIUseThisAbility(PlayerManager playerPerformingAction)
    {
        if (playerPerformingAction.isPerformingAction)
            return false;

        if (!playerPerformingAction.playerLocomotionManager.isGrounded)
            return false;

        if (playerPerformingAction.playerNetworkManager.isJumping.Value)
            return false;

        if (playerPerformingAction.playerNetworkManager.currentStamina.Value <= 0)
            return false;

        if (playerPerformingAction.playerNetworkManager.currentFocusPoints.Value <= 0)
            return false;

        return true;
    }

    public virtual void PlayAttackAnimationBasedOnAttackType(PlayerManager playerPerformingAction)
    {
        if (playerPerformingAction.playerCombatManager.currentAttackType == AttackType.SquareOffLightAttack01)
        {
            playerPerformingAction.playerAnimatorManager.PlayerTargetActionAnimationInstantly(lightAttackAnimation, true);
        }
        else if (playerPerformingAction.playerCombatManager.currentAttackType == AttackType.SquareOffHeavyAttack01)
        {
            playerPerformingAction.playerAnimatorManager.PlayerTargetActionAnimationInstantly(heavyAttackAnimation, true);
        }
    }

    public override void Deduction(PlayerManager playerPerformingAction)
    {
        if (playerPerformingAction.playerCombatManager.currentAttackType == AttackType.SquareOffLightAttack01)
        {
            playerPerformingAction.playerNetworkManager.currentFocusPoints.Value -= lightAttack_focusPointsCost;
            playerPerformingAction.playerNetworkManager.currentStamina.Value -= lightAttack_staminaCost;
        }
        else if (playerPerformingAction.playerCombatManager.currentAttackType == AttackType.SquareOffHeavyAttack01)
        {
            playerPerformingAction.playerNetworkManager.currentFocusPoints.Value -= heavyAttack_focusPointsCost;
            playerPerformingAction.playerNetworkManager.currentStamina.Value -= heavyAttack_staminaCost;
        }
    }

    public override void AnimationStartEvent(PlayerManager playerPerformingAction)
    {
        playerPerformingAction.playerCombatManager.canPerformSquareOffTypeAshOfWar = true;
    }

    public override void AnimationEndEvent(PlayerManager playerPerformingAction)
    {
        playerPerformingAction.playerCombatManager.canPerformSquareOffTypeAshOfWar = false;
    }

}
