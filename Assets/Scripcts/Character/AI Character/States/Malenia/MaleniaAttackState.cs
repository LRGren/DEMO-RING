using UnityEngine;

[CreateAssetMenu(menuName = "A.I/AI States/Boss/Malenia/Malenia Attack State")]
public class MaleniaAttackState : AttackState
{
    public override AIState Tick(AICharacterManager aiCharacterManager)
    {
        if (aiCharacterManager is not AIMaleniaCharacterManager malenia)
            return base.Tick(aiCharacterManager);

        var maleniaCombat = malenia.maleniaCombatManager;
        var animator = aiCharacterManager.animator;
        int layer = animator.GetLayerIndex("Action Override");

        bool isPlayingHitReaction = layer >= 0 &&
            (animator.GetCurrentAnimatorStateInfo(layer).IsTag("HitReaction") ||
             (animator.IsInTransition(layer) &&
              animator.GetNextAnimatorStateInfo(layer).IsTag("HitReaction")));

        if (isPlayingHitReaction || (maleniaCombat.attackInterrupted && aiCharacterManager.isPerformingAction))
        {
            maleniaCombat.canCombo = false;
            return this;
        }

        if (maleniaCombat.attackInterrupted)
        {
            var nextState = maleniaCombat.currentTarget ? aiCharacterManager.combatStance : (AIState)aiCharacterManager.idle;
            return SwitchState(aiCharacterManager, nextState);
        }

        if (hasPerformedAttack && maleniaCombat.canCombo)
        {
            maleniaCombat.canCombo = false;

            var nextAttack = currentAttack?.comboAction;
            var combat = aiCharacterManager.aiCharacterCombatManager;
            var target = combat.currentTarget;

            if (nextAttack != null && target != null && !target.isDead.Value &&
                combat.distanceFromTarget >= nextAttack.minimumAttackDistance &&
                combat.distanceFromTarget <= nextAttack.maximumAttackDistance &&
                combat.viewableAngle >= nextAttack.minimumAttackAngle &&
                combat.viewableAngle <= nextAttack.maximumAttackAngle)
            {
                maleniaCombat.CloseInterruptWindow();
                currentAttack = nextAttack;
                PerformAttack(aiCharacterManager);
                return this;
            }
        }

        return base.Tick(aiCharacterManager);
    }

    protected override void ResetStateFlags(AICharacterManager aiCharacterManager)
    {
        base.ResetStateFlags(aiCharacterManager);

        if (aiCharacterManager is AIMaleniaCharacterManager malenia)
        {
            var combat = malenia.maleniaCombatManager;
            combat.attackInterrupted = false;
            combat.canCombo = false;
            combat.CloseInterruptWindow();
        }
    }
}
