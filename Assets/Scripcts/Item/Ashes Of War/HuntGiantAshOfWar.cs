using UnityEngine;

[CreateAssetMenu(menuName = "Items/Ash Of War/Hunt Giant")]
public class HuntGiantAshOfWar : AshOfWar
{
    public override void AttemptToPerformAction(PlayerManager playerPerformingAction)
    {
        base.AttemptToPerformAction(playerPerformingAction);

        if (!CanIUseThisAbility(playerPerformingAction))
            return;

        DeductStamina(playerPerformingAction);
        DeductFocusPoints(playerPerformingAction);

        // Perform the actual ability
        playerPerformingAction.playerCombatManager.currentAttackType = AttackType.HuntGiant01;
        playerPerformingAction.playerAnimatorManager.PlayerTargetActionAnimationInstantly("Hunt_Giant_01", true);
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
}
