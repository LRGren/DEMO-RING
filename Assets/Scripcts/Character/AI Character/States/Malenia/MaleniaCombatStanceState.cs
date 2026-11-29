using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[CreateAssetMenu(menuName = "A.I/AI States/Boss/Malenia/Malenia Combat Stance State")]
public class MaleniaCombatStanceState : CombatStanceState
{
    private int orbitDirection = 1;
    private float orbitEndTime = 0f;
    private bool hasStartedOrbit = false;

    [Header("Lunge Attack")]
    private float nextLungeAttackTime = 0f;
    [SerializeField] private AICharacterAttackAction midLungeAttackAction;


    override public AIState Tick(AICharacterManager aiCharacterManager)
    {
        AIMaleniaCharacterManager malenia = aiCharacterManager as AIMaleniaCharacterManager;

        if (aiCharacterManager.isPerformingAction)
            return this;

        if (malenia.maleniaCombatManager.currentTarget == null)
            return SwitchState(aiCharacterManager, aiCharacterManager.idle);

        if (malenia.maleniaCombatManager.currentDistanceBand == DistanceType.Mid)
        {
            if (!hasStartedOrbit)
            {
                orbitDirection = Random.Range(0, 2) == 0 ? -1 : 1;
                orbitEndTime = Time.time + 2f;
                hasStartedOrbit = true;
            }

            if (Time.time < orbitEndTime || malenia.maleniaCombatManager.actionRecoveryTimer > 0)
            {
                NavMeshPath navMeshPath = new NavMeshPath();
                aiCharacterManager.navMeshAgent.CalculatePath(malenia.maleniaCombatManager.currentTarget.transform.position, navMeshPath);
                aiCharacterManager.navMeshAgent.SetPath(navMeshPath);

                // 计算boos朝向目标的方向向量
                Vector3 direction = malenia.maleniaCombatManager.currentTarget.transform.position - aiCharacterManager.transform.position;
                direction.y = 0;
                aiCharacterManager.transform.forward = Vector3.Slerp(aiCharacterManager.transform.forward, direction.normalized,
                                                    aiCharacterManager.aiCharacterLocomotionManager.agentRotationSpeed * Time.deltaTime);

                malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(orbitDirection, 0, false);
            }
            else if (CanPerformLungeAttack(malenia))
            {
                aiCharacterManager.attack.currentAttack = midLungeAttackAction;
                return SwitchState(aiCharacterManager, aiCharacterManager.attack);
            }
            else if (Time.time >= orbitEndTime && malenia.maleniaCombatManager.actionRecoveryTimer <= 0)
            {
                malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(0, 1, false);
            }
            else
            {
                malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(orbitDirection, 0, false);
            }

            return this;
        }

        hasStartedOrbit = false;

        if (malenia.maleniaCombatManager.currentDistanceBand == DistanceType.Far)
            return SwitchState(aiCharacterManager, aiCharacterManager.pursueTarget);

        if (malenia.maleniaCombatManager.currentDistanceBand == DistanceType.Near || malenia.maleniaCombatManager.currentDistanceBand == DistanceType.PointBlank)
        {
            return base.Tick(aiCharacterManager);
        }

        return this;
    }

    private bool CanPerformLungeAttack(AIMaleniaCharacterManager malenia)
    {
        if (Time.time >= nextLungeAttackTime && malenia.maleniaCombatManager.currentDistanceBand == DistanceType.Mid)
        {
            if (malenia.maleniaCombatManager.currentTarget != null)
            {
                Vector3 directionToTarget = malenia.maleniaCombatManager.currentTarget.transform.position - malenia.transform.position;
                float angleToTarget = Vector3.Angle(malenia.transform.forward, directionToTarget);

                if (angleToTarget <= midLungeAttackAction.maximumAttackAngle && angleToTarget >= midLungeAttackAction.minimumAttackAngle)
                {
                    float distanceToTarget = directionToTarget.magnitude;

                    if (distanceToTarget <= midLungeAttackAction.maximumAttackDistance && distanceToTarget >= midLungeAttackAction.minimumAttackDistance)
                    {
                        nextLungeAttackTime = Time.time + midLungeAttackAction.attackRecoveryTime;
                        return true;
                    }
                }
            }
        }
        return false;
    }
}
