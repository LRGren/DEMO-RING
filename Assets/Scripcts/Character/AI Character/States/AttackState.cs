using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "A.I/AI States/Attack State")]
public class AttackState : AIState
{
    [Header("Current Attack")]
    [HideInInspector] public AICharacterAttackAction currentAttack;
    [HideInInspector] public bool willPerformCombo = false;

    [Header("State Flags")]
    protected bool hasPerformedAttack = false;
    protected bool hasPerformedCombo = false;

    [Header("Pivot After Attack")]
    [SerializeField] protected bool pivotAfterAttack = false;

    public override AIState Tick(AICharacterManager aiCharacter)
    {
        if (aiCharacter.aiCharacterCombatManager.currentTarget == null)
            return SwitchState(aiCharacter, aiCharacter.idle);

        if (aiCharacter.isDead.Value)
            return SwitchState(aiCharacter, aiCharacter.idle);


        // Rotate towards the target
        float rotationSpeedOverride = currentAttack != null ? currentAttack.attackRotationSpeedOverride : 0f;
        aiCharacter.aiCharacterCombatManager.RotateTowardsTargetWhilstAttacking(aiCharacter, rotationSpeedOverride);

        // 更新Animator中的"Vertical"参数'
        aiCharacter.characterAnimatorManager.UpdateAnimatorMovementParameters(0, 0, false);

        if (willPerformCombo && !hasPerformedCombo && hasPerformedAttack)
        {
            if (currentAttack.comboAction != null)
            {
                if (aiCharacter.aiCharacterCombatManager.actionRecoveryTimer > 0)
                    return this;

                currentAttack = currentAttack.comboAction[Random.Range(0, currentAttack.comboAction.Count)];
                hasPerformedCombo = true;
                hasPerformedAttack = false;
                willPerformCombo = false;
                PerformAttack(aiCharacter);

                return this;
            }
        }

        if (aiCharacter.isPerformingAction)
            return this;

        if (!hasPerformedAttack)
        {
            if (aiCharacter.aiCharacterCombatManager.actionRecoveryTimer > 0)
                return this;

            PerformAttack(aiCharacter);

            return this;
        }

        if (pivotAfterAttack)
            aiCharacter.aiCharacterCombatManager.PivotTowardsTarget(aiCharacter);

        return SwitchState(aiCharacter, aiCharacter.combatStance);
    }

    protected void PerformAttack(AICharacterManager aiCharacter)
    {
        if (aiCharacter.aiCharacterCombatManager is AIBossCharacterCombatManager bossCombat)
        {
            bossCombat.isPerformingAttackAction = true;
        }

        hasPerformedAttack = true;
        currentAttack.AttemptToPerformAction(aiCharacter);
        aiCharacter.aiCharacterCombatManager.actionRecoveryTimer = currentAttack.attackRecoveryTime;
    }

    public void ResetAttackForRespawn(AICharacterManager aiCharacter)
    {
        ResetStateFlags(aiCharacter);
        currentAttack = null;
        willPerformCombo = false;
    }

    protected override void ResetStateFlags(AICharacterManager aiCharacter)
    {
        if (aiCharacter.aiCharacterCombatManager is AIBossCharacterCombatManager bossCombat)
        {
            bossCombat.isPerformingAttackAction = false;
            aiCharacter.characterStatsManager.poiseResetTimer = 0;
            aiCharacter.characterStatsManager.totalPoiseDamage = 0;
        }

        base.ResetStateFlags(aiCharacter);

        hasPerformedAttack = false;
        hasPerformedCombo = false;
    }

}
