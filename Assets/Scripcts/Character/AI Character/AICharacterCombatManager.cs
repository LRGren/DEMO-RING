using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class AICharacterCombatManager : CharacterCombatManager
{
    protected AICharacterManager aiCharacterManager;
    [Header("Action Recovery Time")]
    public float actionRecoveryTimer = 0f;

    [Header("Pivot")]
    public bool enablePivot = true;

    [Header("Target Information")]
    public float distanceFromTarget;
    public float viewableAngle;
    public Vector3 targetDirection;

    [Header("Detection")]
    [SerializeField] private float detectionRadius = 15f;
    public float minimumFOV = -35f;
    public float maximumFOV = 35f;

    [Header("Attack Rotation Speed")]
    public float attackRotationSpeed = 180;

    [Header("Stance Settings")]
    public float maxStance = 100f;
    public float currentStance;
    [SerializeField] float stanceRegenRationPerSecond = 15f;
    [SerializeField] bool ignoreStanceBreak = false;
    [SerializeField] private bool canBeLaunched = true;

    public bool CanBeLaunched => canBeLaunched;

    [Header("Stance Timer")]
    private float stanceTickTimer = 0f;
    private int launchReactionRequestedFrame = -1;
    [SerializeField] float stanceRegenerationTimer = 15f;
    [SerializeField] float defaultTimeUntilStanceRegenerationBegins = 15f;


    protected override void Awake()
    {
        base.Awake();
        aiCharacterManager = GetComponent<AICharacterManager>();
        lockOnTransform = GetComponentInChildren<LockOnTransform>().transform;

        currentStance = maxStance;
    }

    private void FixedUpdate()
    {
        HandleStanceBreak();
    }

    protected virtual bool CanTriggerStanceBreak => true;

    public void HandleStanceBreak()
    {
        if (!aiCharacterManager.IsOwner)
            return;

        if (aiCharacterManager.isDead.Value)
            return;

        if (currentStance <= 0 && IsLaunchReactionPlaying())
            return;

        if (stanceRegenerationTimer > 0)
        {
            stanceRegenerationTimer -= Time.deltaTime;
        }
        else
        {
            stanceRegenerationTimer = 0;
            if (currentStance < maxStance)
            {
                stanceTickTimer += Time.deltaTime;

                if (stanceTickTimer >= 1f)
                {
                    currentStance += stanceRegenRationPerSecond;
                    stanceTickTimer = 0f;
                }
            }
            else
            {
                currentStance = maxStance;
            }
        }

        if (currentStance <= 0 && CanTriggerStanceBreak)
        {
            DamageIntensity damageIntensity = WorldUtilityManager.instance.GetDamageIntensityBasedOnPoiseDamage(previousPoiseDamageTaken);

            if (damageIntensity == DamageIntensity.Colossal)
            {
                currentStance = 1;
                return;
            }

            currentStance = maxStance;

            if (ignoreStanceBreak)
            {
                return;
            }

            aiCharacterManager.characterAnimatorManager.PlayerTargetActionAnimationInstantly("Stance_Break_01", true);

        }
    }

    public virtual void ResetCombatForRespawn()
    {
        SetTarget(null);
        aiCharacterManager.aiCharacterNetworkManager.currentTargetNetworkObjectID.Value = 0;
        actionRecoveryTimer = 0f;
        currentStance = maxStance;
        stanceRegenerationTimer = 0f;
        stanceTickTimer = 0f;
        launchReactionRequestedFrame = -1;
        previousPoiseDamageTaken = 0f;
        aiCharacterManager.characterStatsManager.totalPoiseDamage = 0f;
        aiCharacterManager.characterStatsManager.poiseResetTimer = 0f;
        CloseAllDamageColliders();
    }

    public void ResetStanceForLaunchReaction()
    {
        currentStance = maxStance;
        stanceTickTimer = 0f;
        stanceRegenerationTimer = defaultTimeUntilStanceRegenerationBegins;
        launchReactionRequestedFrame = Time.frameCount;
    }

    private bool IsLaunchReactionPlaying()
    {
        // Damage can arrive before the Animator evaluates the requested crossfade.
        if (launchReactionRequestedFrame >= 0 && Time.frameCount - launchReactionRequestedFrame <= 1)
            return true;

        var animator = aiCharacterManager.animator;
        int layer = animator.GetLayerIndex("Action Override");
        if (layer < 0)
            return false;

        int launchState = Animator.StringToHash(aiCharacterManager.characterAnimatorManager.hit_launch_up_01);
        return animator.GetCurrentAnimatorStateInfo(layer).shortNameHash == launchState ||
               (animator.IsInTransition(layer) &&
                animator.GetNextAnimatorStateInfo(layer).shortNameHash == launchState);
    }

    public void DamageStance(float stanceDamage)
    {
        stanceRegenerationTimer = defaultTimeUntilStanceRegenerationBegins;

        currentStance -= stanceDamage;
    }

    public void FindATargetViaLineOfSight(AICharacterManager aiCharacter)
    {
        if (currentTarget != null)
            return;

        Collider[] colliders = Physics.OverlapSphere(aiCharacter.transform.position, detectionRadius, WorldUtilityManager.instance.GetCharacterLayers());

        for (int i = 0; i < colliders.Length; i++)
        {
            CharacterManager targetCharacter = colliders[i].GetComponent<CharacterManager>();

            if (targetCharacter == null)
                continue;

            if (targetCharacter == aiCharacter)
                continue;

            if (targetCharacter.isDead.Value)
                continue;

            if (WorldUtilityManager.instance.CanIDamageThisTarget(aiCharacter.characterGroup, targetCharacter.characterGroup))
            {
                //判断是否在视线范围内
                Vector3 targetDirection = targetCharacter.transform.position - aiCharacter.transform.position;
                float angleToPotentialTarget = Vector3.Angle(aiCharacter.transform.forward, targetDirection);

                if (angleToPotentialTarget >= minimumFOV && angleToPotentialTarget <= maximumFOV)
                {
                    if (WorldUtilityManager.instance.IsTargetBlockedByEnvironment(aiCharacter.characterCombatManager.lockOnTransform.position, targetCharacter.characterCombatManager.lockOnTransform.position))
                    {
                        //Debug.DrawLine(aiCharacter.characterCombatManager.lockOnTransform.position, targetCharacter.transform.position, Color.red, 0.1f);
                        //Debug.Log("Blocked by environment");
                        //Debug.Log("Target Blocked by Environment: " + targetCharacter.name);
                    }
                    else
                    {
                        targetDirection = targetCharacter.transform.position - aiCharacter.transform.position;
                        viewableAngle = WorldUtilityManager.instance.GetAngleOfTarget(transform, targetDirection);

                        aiCharacter.characterCombatManager.SetTarget(targetCharacter);

                        if (enablePivot)
                            PivotTowardsTarget(aiCharacter);

                        // Debug.Log("Target Found: " + targetCharacter.name);
                    }
                }
            }
        }
    }

    public virtual void PivotTowardsTarget(AICharacterManager aiCharacter)
    {
        if (aiCharacter.isPerformingAction)
            return;

        // --- 右转逻辑 (正数) ---
        if (viewableAngle >= 20f && viewableAngle <= 60f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_45", true);
        }
        else if (viewableAngle > 60f && viewableAngle <= 110f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_90", true);
        }
        else if (viewableAngle > 110f && viewableAngle <= 150f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_135", true);
        }
        else if (viewableAngle > 150f && viewableAngle <= 180f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_180", true);
        }

        // --- 左转逻辑 (负数) ---
        else if (viewableAngle <= -20f && viewableAngle >= -60f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_45", true);
        }
        else if (viewableAngle < -60f && viewableAngle >= -110f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_90", true);
        }
        else if (viewableAngle < -110f && viewableAngle >= -150f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_135", true);
        }
        else if (viewableAngle < -150f && viewableAngle >= -180f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_180", true);
        }
    }

    public void RotateTowardsAgent(AICharacterManager aiCharacter)
    {
        if (aiCharacter.aiCharacterNetworkManager.isMoving.Value)
        {
            aiCharacter.transform.rotation = aiCharacter.navMeshAgent.transform.rotation;
        }
    }

    public void RotateTowardsTargetWhilstAttacking(AICharacterManager aiCharacter, float rotationSpeedOverride = 0f)
    {
        if (currentTarget == null)
            return;

        if (!aiCharacter.characterLocomotionManager.canRotate)
            return;

        if (!aiCharacter.isPerformingAction)
            return;

        Vector3 tmp_TargetDirection = currentTarget.transform.position - aiCharacter.transform.position;
        tmp_TargetDirection.y = 0;

        if (tmp_TargetDirection.sqrMagnitude < 0.0001f)
        {
            tmp_TargetDirection = aiCharacter.transform.forward;
        }
        else
        {
            tmp_TargetDirection.Normalize();
        }


        Quaternion tmp_TargetRotation = Quaternion.LookRotation(tmp_TargetDirection);

        float windowSpeed = aiCharacter.characterLocomotionManager.AttackTurnWindowSpeed;
        float rotationSpeed = rotationSpeedOverride > 0f ? rotationSpeedOverride : attackRotationSpeed;
        if (windowSpeed > 0f)
            rotationSpeed = windowSpeed;

        aiCharacter.transform.rotation = Quaternion.RotateTowards(aiCharacter.transform.rotation, tmp_TargetRotation, rotationSpeed * Time.deltaTime);
    }

    public void HandleActionRecovery(AICharacterManager aiCharacter)
    {
        if (actionRecoveryTimer > 0)
        {
            if (!aiCharacter.isPerformingAction)
            {
                actionRecoveryTimer -= Time.deltaTime;
            }
        }
    }

}
