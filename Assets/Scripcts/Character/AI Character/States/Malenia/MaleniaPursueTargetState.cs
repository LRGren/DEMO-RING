using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[CreateAssetMenu(menuName = "A.I/AI States/Boss/Malenia/Malenia Pursue Target State")]
public class MaleniaPursueTargetState : PursueTargetState
{
    public override AIState Tick(AICharacterManager aiCharacterManager)
    {
        AIMaleniaCharacterManager malenia = aiCharacterManager as AIMaleniaCharacterManager;

        //检测是否正在播放动画isPerformingAction，如果是，不做任何操作
        if (aiCharacterManager.isPerformingAction)
            return this;

        //检测是否有目标，如果没有，返回IdleState
        if (aiCharacterManager.aiCharacterCombatManager.currentTarget == null)
            return aiCharacterManager.idle;

        //检测是否开启NavMeshAgent，如果没有，开启NavMeshAgent
        if (!aiCharacterManager.navMeshAgent.enabled)
            aiCharacterManager.navMeshAgent.enabled = true;

        if (aiCharacterManager.aiCharacterCombatManager.enablePivot)
        {
            if ((aiCharacterManager.aiCharacterCombatManager.viewableAngle < aiCharacterManager.aiCharacterCombatManager.minimumFOV ||
                aiCharacterManager.aiCharacterCombatManager.viewableAngle > aiCharacterManager.aiCharacterCombatManager.maximumFOV) &&
                !WorldUtilityManager.instance.IsTargetBlockedByEnvironment(aiCharacterManager.characterCombatManager.lockOnTransform.position, aiCharacterManager.aiCharacterCombatManager.currentTarget.transform.position))
                aiCharacterManager.aiCharacterCombatManager.PivotTowardsTarget(aiCharacterManager);
        }

        aiCharacterManager.aiCharacterLocomotionManager.RotateTowardsAgent(aiCharacterManager);

        // 检查是否突进攻击，如果是，返回AttackState
        if (malenia.maleniaCombatManager.currentDistanceBand == DistanceType.Far &&
            aiCharacterManager.combatStance is MaleniaCombatStanceState stance &&
            stance.TryChooseOpeningAttack(malenia, out AICharacterAttackAction chosenAttack))
        {
            aiCharacterManager.attack.currentAttack = chosenAttack;
            return SwitchState(aiCharacterManager, aiCharacterManager.attack);
        }

        //检测是否在攻击范围内，如果是，返回CombatStanceState
        if (malenia.maleniaCombatManager.currentDistanceBand != DistanceType.Far)
            return SwitchState(aiCharacterManager, aiCharacterManager.combatStance);

        //检测是否在追击范围内，如果不是（目标过远），回家

        //如果以上条件都不满足，继续追击目标
        NavMeshPath navMeshPath = new NavMeshPath();
        aiCharacterManager.navMeshAgent.CalculatePath(aiCharacterManager.aiCharacterCombatManager.currentTarget.transform.position, navMeshPath);
        aiCharacterManager.navMeshAgent.SetPath(navMeshPath);

        //如果现在距离是Far，且目标距离大于Far，则需要提高速度
        if (malenia.maleniaCombatManager.currentDistanceBand == DistanceType.Far)
        {
            malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(0, 2, true);
        }
        else
        {
            malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(0, 1, false);
        }

        return this;
    }
}
