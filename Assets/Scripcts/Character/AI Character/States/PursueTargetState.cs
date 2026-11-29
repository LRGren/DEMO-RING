using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[CreateAssetMenu(menuName = "A.I/AI States/Pursue Target State")]
public class PursueTargetState : AIState
{
    public override AIState Tick(AICharacterManager aiCharacterManager)
    {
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

        //检测是否在攻击范围内，如果是，返回CombatStanceState
        if (aiCharacterManager.aiCharacterCombatManager.distanceFromTarget <= aiCharacterManager.navMeshAgent.stoppingDistance)
            return SwitchState(aiCharacterManager, aiCharacterManager.combatStance);

        //检测是否在追击范围内，如果不是（目标过远），回家

        //如果以上条件都不满足，继续追击目标
        NavMeshPath navMeshPath = new NavMeshPath();
        aiCharacterManager.navMeshAgent.CalculatePath(aiCharacterManager.aiCharacterCombatManager.currentTarget.transform.position, navMeshPath);
        aiCharacterManager.navMeshAgent.SetPath(navMeshPath);

        //如果现在距离是Far，且目标距离大于Far，则需要提高速度


        return this;
    }
}
