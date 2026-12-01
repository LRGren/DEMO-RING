using UnityEngine;

[CreateAssetMenu(menuName = "A.I/AI States/Boss/Malenia/Malenia Attack State")]
public class MaleniaAttackState : AttackState
{
    [Header("Step Back Attack")]
    public float stepBackAttackChance = 20f;
    [SerializeField] private AICharacterAttackAction stepBackAttackAction;

    [Header("Evade Attack")]
    [SerializeField] private float maxEvadeDistance;
    [SerializeField] private float evadeOffsetPerFrame;
    private float evadeDistance = 0f;

    public override AIState Tick(AICharacterManager aiCharacterManager)
    {
        if (aiCharacterManager is not AIMaleniaCharacterManager malenia)
            return base.Tick(aiCharacterManager);

        if (malenia.characterNetworkManager.isBeingRiposted.Value)
            return this;

        // 打断逻辑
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

        // 特殊攻击逻辑
        bool isEvading = layer >= 0 && animator.GetCurrentAnimatorStateInfo(layer).IsTag("Evade");
        if (isEvading && maleniaCombat.currentTarget != null)
        {
            Vector3 direction = maleniaCombat.currentTarget.transform.position - aiCharacterManager.transform.position;
            direction.y = 0;
            direction.Normalize();
            if (evadeDistance < maxEvadeDistance)
            {
                var remainingDistance = maxEvadeDistance - evadeDistance;
                var move = Mathf.Min(evadeOffsetPerFrame * Time.deltaTime, remainingDistance);
                evadeDistance += move;
                malenia.characterController.Move(direction * move);
            }
            else
                evadeDistance = 0;
        }
        // 连击
        if (hasPerformedAttack && maleniaCombat.canCombo)
        {
            maleniaCombat.canCombo = false;

            var nextAttack = currentAttack?.comboAction;
            var combat = aiCharacterManager.aiCharacterCombatManager;
            var target = combat.currentTarget;

            // 优先判断 特殊后撤COMBO
            if (animator.GetCurrentAnimatorStateInfo(layer).IsName("Malenia_Erratic_01") &&
                malenia.maleniaCombatManager.currentDistanceBand < DistanceType.Mid &&
                stepBackAttackAction != null && target != null && !target.isDead.Value &&
                combat.distanceFromTarget >= stepBackAttackAction.minimumAttackDistance &&
                combat.distanceFromTarget <= stepBackAttackAction.maximumAttackDistance &&
                combat.viewableAngle >= stepBackAttackAction.minimumAttackAngle &&
                combat.viewableAngle <= stepBackAttackAction.maximumAttackAngle)
            {
                if (Random.Range(0f, 100f) < stepBackAttackChance)
                {
                    maleniaCombat.CloseInterruptWindow();
                    RecordAttackFinished(aiCharacterManager);
                    currentAttack = stepBackAttackAction;
                    PerformAttack(aiCharacterManager);
                    return this;
                }
            }

            // 继续COMBO
            if (nextAttack != null && target != null && !target.isDead.Value &&
                combat.distanceFromTarget >= nextAttack.minimumAttackDistance &&
                combat.distanceFromTarget <= nextAttack.maximumAttackDistance &&
                combat.viewableAngle >= nextAttack.minimumAttackAngle &&
                combat.viewableAngle <= nextAttack.maximumAttackAngle)
            {
                maleniaCombat.CloseInterruptWindow();
                RecordAttackFinished(aiCharacterManager);
                currentAttack = nextAttack;
                PerformAttack(aiCharacterManager);
                return this;
            }
        }
        return base.Tick(aiCharacterManager);
    }

    protected override void ResetStateFlags(AICharacterManager aiCharacterManager)
    {
        if (hasPerformedAttack &&
            aiCharacterManager.combatStance &&
            aiCharacterManager.combatStance is MaleniaCombatStanceState stance)
        {
            stance.RecordAttackFinished(currentAttack);
        }

        base.ResetStateFlags(aiCharacterManager);

        if (aiCharacterManager is AIMaleniaCharacterManager malenia)
        {
            var combat = malenia.maleniaCombatManager;
            combat.attackInterrupted = false;
            combat.canCombo = false;
            combat.CloseInterruptWindow();
        }
    }

    protected virtual void RecordAttackFinished(AICharacterManager aiCharacterManager)
    {
        if (hasPerformedAttack &&
            aiCharacterManager.combatStance &&
            aiCharacterManager.combatStance is MaleniaCombatStanceState stance)
        {
            stance.RecordAttackFinished(currentAttack);
        }
    }
}
