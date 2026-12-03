using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[CreateAssetMenu(menuName = "A.I/AI States/Boss/Malenia/Malenia Combat Stance State")]
public class MaleniaCombatStanceState : CombatStanceState
{
    [Header("Evade")]
    private bool wasTargetAttacking;
    public int EvadeChance = 75;
    public const int EvadeLeftAttackIndex = 0;
    public const int EvadeRightAttackIndex = 1;
    public const int EvadeBackAttackIndex = 2;
    public const int EvadeBackLongAttackIndex = 3;
    private float nextEvadeReactionTime = 0f;

    [Header("Orbiting")]
    private int orbitDirection = 1;
    private float orbitEndTime = 0f;
    private bool hasStartedOrbit = false;
    private const float repositionDistance = 1.5f;
    private bool isRepositioning = false;
    private Vector3 repositionDestination;
    private Vector2 repositionInput;

    [System.Serializable]
    private class AttackOption
    {
        public AICharacterAttackAction action;
        public DistanceType[] allowedBands;
        public float cooldownAfterUse;
    }

    [Header("Opening Attacks")]
    [SerializeField] private AttackOption[] openingAttacks;

    private readonly Dictionary<AICharacterAttackAction, float> nextAvailableTime = new();

    override public AIState Tick(AICharacterManager aiCharacterManager)
    {
        AIMaleniaCharacterManager malenia = aiCharacterManager as AIMaleniaCharacterManager;

        var combat = malenia.maleniaCombatManager;
        if (combat.currentTarget == null)
        {
            StopRepositioning(malenia);
            hasStartedOrbit = false;
            return SwitchState(aiCharacterManager, aiCharacterManager.idle);
        }
        bool isAttacking = combat.currentTarget.characterNetworkManager.isAttacking.Value;
        bool justStartedAttack = isAttacking && !wasTargetAttacking;
        wasTargetAttacking = isAttacking;

        if (aiCharacterManager.isPerformingAction)
            return this;

        // 玩家朝向boss攻击
        Vector3 directionToBoss = malenia.transform.position - combat.currentTarget.transform.position;
        directionToBoss.y = 0f;

        float angle = Vector3.Angle(combat.currentTarget.transform.forward, directionToBoss);
        bool isThreateningBoss = directionToBoss.sqrMagnitude <= 4.5f * 4.5f && angle <= 65f;
        if (justStartedAttack && combat.actionRecoveryTimer <= 0 && isThreateningBoss && Time.time >= nextEvadeReactionTime)
        {
            int roll = Random.Range(0, 100);
            var evadeAction = ChooseReactionEvade(malenia);
            if (roll < EvadeChance && evadeAction != null)
            {
                nextEvadeReactionTime = Time.time + 1.5f;
                StopRepositioning(malenia);
                aiCharacterManager.attack.currentAttack = evadeAction.action;
                return SwitchState(aiCharacterManager, aiCharacterManager.attack);
            }
        }

        if (combat.currentDistanceBand == DistanceType.Mid)
        {
            if (!hasStartedOrbit)
            {
                StopRepositioning(malenia);
                orbitDirection = Random.Range(0, 2) == 0 ? -1 : 1;
                orbitEndTime = Time.time + 2f;
                hasStartedOrbit = true;
            }

            if (Time.time < orbitEndTime || combat.actionRecoveryTimer > 0)
            {
                OrbitAroundTarget(malenia);
                return this;
            }

            if (TryChooseOpeningAttack(malenia, out AICharacterAttackAction chosenAttack))
            {
                StopRepositioning(malenia);
                aiCharacterManager.attack.currentAttack = chosenAttack;
                return SwitchState(aiCharacterManager, aiCharacterManager.attack);
            }

            OrbitAroundTarget(malenia);
            return this;
        }

        if (hasStartedOrbit)
        {
            StopRepositioning(malenia);
            hasStartedOrbit = false;
        }

        if (combat.currentDistanceBand == DistanceType.Far)
        {
            StopRepositioning(malenia);
            return SwitchState(aiCharacterManager, aiCharacterManager.pursueTarget);
        }

        if (combat.currentDistanceBand == DistanceType.Near || combat.currentDistanceBand == DistanceType.PointBlank)
        {
            if (ContinueRepositioning(malenia))
                return this;

            // 站着时先尝试原地转身。
            if (combat.enablePivot && !aiCharacterManager.aiCharacterNetworkManager.isMoving.Value)
            {
                combat.PivotTowardsTarget(aiCharacterManager);

                // 有角度需要转，而且确实开始播动画了，就等它转完。
                if (aiCharacterManager.isPerformingAction)
                    return this;
            }

            if (TryChooseOpeningAttack(malenia, out AICharacterAttackAction chosenAttack))
            {
                aiCharacterManager.attack.currentAttack = chosenAttack;
                return SwitchState(aiCharacterManager, aiCharacterManager.attack);
            }

            // 没招可出就后退。
            if (malenia.maleniaCombatManager.actionRecoveryTimer <= 0 && (TryStepBack(malenia) || TryStepSide(malenia, 1) || TryStepSide(malenia, -1)))
                return this;

            return this;
        }

        return this;
    }

    private void OrbitAroundTarget(AIMaleniaCharacterManager malenia)
    {
        Vector3 toTarget = malenia.maleniaCombatManager.currentTarget.transform.position - malenia.transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            malenia.transform.forward = Vector3.Slerp(
                malenia.transform.forward,
                toTarget.normalized,
                malenia.aiCharacterLocomotionManager.agentRotationSpeed * Time.deltaTime);
        }

        if (ContinueRepositioning(malenia) || TryStepSide(malenia, orbitDirection))
            return;

        if (TryStepSide(malenia, -orbitDirection))
        {
            orbitDirection = -orbitDirection;
            return;
        }

        if (!TryStepBack(malenia))
            malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(0, 0, false);
    }

    private bool ContinueRepositioning(AIMaleniaCharacterManager malenia)
    {
        if (!isRepositioning)
            return false;

        var agent = malenia.navMeshAgent;
        if (agent.isActiveAndEnabled && agent.isOnNavMesh &&
            Vector3.Distance(malenia.transform.position, repositionDestination) > agent.stoppingDistance &&
            (agent.pathPending || (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete)))
        {
            malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(repositionInput.x, repositionInput.y, false);
            return true;
        }

        StopRepositioning(malenia);
        return false;
    }

    private void StopRepositioning(AIMaleniaCharacterManager malenia)
    {
        if (!isRepositioning)
            return;

        isRepositioning = false;

        var agent = malenia.navMeshAgent;
        if (agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.ResetPath();

        malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(0, 0, false);
    }

    private bool IsInAttackRange(AIMaleniaCharacterManager malenia, AICharacterAttackAction action)
    {
        var target = malenia.maleniaCombatManager.currentTarget;
        if (action == null || target == null)
            return false;

        Vector3 directionToTarget = target.transform.position - malenia.transform.position;
        float angle = Vector3.Angle(malenia.transform.forward, directionToTarget);
        float distance = directionToTarget.magnitude;
        return angle >= action.minimumAttackAngle && angle <= action.maximumAttackAngle &&
               distance >= action.minimumAttackDistance && distance <= action.maximumAttackDistance;
    }

    private bool CanUseAttack(AIMaleniaCharacterManager malenia, AttackOption option)
    {
        if (option == null || option.action == null)
            return false;

        DistanceType band = malenia.maleniaCombatManager.currentDistanceBand;
        if (option.allowedBands == null || System.Array.IndexOf(option.allowedBands, band) < 0)
            return false;

        if (nextAvailableTime.TryGetValue(option.action, out float readyAt) &&
            Time.time < readyAt)
            return false;

        return IsInAttackRange(malenia, option.action);
    }

    public bool TryChooseOpeningAttack(AIMaleniaCharacterManager malenia, out AICharacterAttackAction chosenAttack)
    {
        chosenAttack = null;

        // 先确认 Boss 当前可以选新招。
        var combat = malenia.maleniaCombatManager;
        var target = combat.currentTarget;
        if (target == null || target.isDead.Value ||
            malenia.isPerformingAction || combat.actionRecoveryTimer > 0 ||
            openingAttacks == null)
        {
            return false;
        }

        // 第一轮：只收集合格招式，并计算总权重。
        List<AttackOption> candidates = new List<AttackOption>();
        int totalWeight = 0;

        foreach (AttackOption option in openingAttacks)
        {
            if (!CanUseAttack(malenia, option))
                continue;

            int weight = option.action.attackWeight;
            if (weight <= 0)
                continue;

            candidates.Add(option);
            totalWeight += weight;
        }

        if (totalWeight == 0)
            return false;

        // 第二轮：抽一个数字，看它落在哪一招的区间里。
        int roll = Random.Range(0, totalWeight);
        int cumulativeWeight = 0;

        foreach (AttackOption option in candidates)
        {
            cumulativeWeight += option.action.attackWeight;

            if (roll < cumulativeWeight)
            {
                chosenAttack = option.action;
                return true;
            }
        }

        return false;
    }

    public void RecordAttackFinished(AICharacterAttackAction action)
    {
        if (action == null)
            return;

        foreach (AttackOption option in openingAttacks)
        {
            if (option.action == action)
            {
                nextAvailableTime[action] = Time.time + option.cooldownAfterUse;
                break;
            }
        }
    }

    private bool TryStepBack(AIMaleniaCharacterManager malenia)
    {
        var direction = malenia.maleniaCombatManager.currentTarget.transform.position - malenia.transform.position;
        direction.y = 0;
        direction = -direction.normalized;

        if (TrySetMovementPath(malenia, malenia.transform.position + direction * repositionDistance, out repositionDestination))
        {
            isRepositioning = true;
            repositionInput = Vector2.down;
            malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(repositionInput.x, repositionInput.y, false);
            return true;
        }

        return false;
    }

    // 1 = right, -1 = left
    private bool TryStepSide(AIMaleniaCharacterManager malenia, int side)
    {
        var direction = Vector3.Cross(Vector3.up, malenia.maleniaCombatManager.currentTarget.transform.position - malenia.transform.position);
        direction *= side;
        direction.y = 0;
        direction = direction.normalized;

        if (TrySetMovementPath(malenia, malenia.transform.position + direction * repositionDistance, out repositionDestination))
        {
            isRepositioning = true;
            repositionInput = new Vector2(side, 0f);
            malenia.characterAnimatorManager.UpdateAnimatorMovementParameters(repositionInput.x, repositionInput.y, false);
            return true;
        }

        return false;
    }

    private bool TrySetMovementPath(AIMaleniaCharacterManager malenia, Vector3 desiredPosition, out Vector3 destination)
    {
        destination = Vector3.zero;
        var agent = malenia.navMeshAgent;
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
            return false;

        NavMeshPath navMeshPath = new NavMeshPath();
        if (!NavMesh.SamplePosition(desiredPosition, out NavMeshHit hit, 0.5f, agent.areaMask))
            return false;

        NavMesh.Raycast(malenia.transform.position, hit.position, out NavMeshHit hitInfo, agent.areaMask);
        if (hitInfo.hit)
            return false;

        if (!agent.CalculatePath(hit.position, navMeshPath))
            return false;

        if (navMeshPath.status != NavMeshPathStatus.PathComplete)
            return false;

        if (!agent.SetPath(navMeshPath))
            return false;

        destination = hit.position;
        return true;
    }

    // 读指令闪避
    private AttackOption ChooseReactionEvade(AIMaleniaCharacterManager malenia)
    {
        int[] indices = { EvadeLeftAttackIndex, EvadeRightAttackIndex, EvadeBackAttackIndex, EvadeBackLongAttackIndex };
        int[] weights = { 33, 33, 24, 10 };

        List<AttackOption> candidates = new List<AttackOption>();
        List<int> candidateWeights = new List<int>();

        int totalWeight = 0;
        for (int i = 0; i < indices.Length; i++)
        {
            int index = indices[i];
            if (index < 0 || index >= openingAttacks.Length)
                continue;

            AttackOption option = openingAttacks[index];
            if (CanUseAttack(malenia, option))
            {
                totalWeight += weights[i];
                candidates.Add(option);
                candidateWeights.Add(weights[i]);
            }
        }

        int roll = Random.Range(0, totalWeight);
        int cumulativeWeight = 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            cumulativeWeight += candidateWeights[i];
            if (roll < cumulativeWeight)
                return candidates[i];
        }

        return null;
    }

}
