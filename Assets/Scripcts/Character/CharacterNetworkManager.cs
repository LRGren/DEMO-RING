using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class CharacterNetworkManager : NetworkBehaviour
{
    private CharacterManager character;

    [Header("Is Active")]
    public NetworkVariable<bool> isActive = new NetworkVariable<bool>(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Position")]
    public NetworkVariable<Vector3> networkPosition = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<Quaternion> networkRotation = new NetworkVariable<Quaternion>(Quaternion.identity, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public Vector3 networkPositionVelocity;
    public float networkPositionSmoothTime = 0.1f;
    public float networkRotationSmoothTime = 0.1f;

    [Header("Animator")]
    public NetworkVariable<float> horizontalMovement = new NetworkVariable<float>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<float> verticalMovement = new NetworkVariable<float>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<float> moveAmount = new NetworkVariable<float>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Target")]
    public NetworkVariable<ulong> currentTargetNetworkObjectID = new NetworkVariable<ulong>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Flags")]
    public NetworkVariable<bool> isParrying = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isParryable = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isBlocking = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isAttacking = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isInvulnerable = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isMoving = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isLockOn = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isSprinting = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isJumping = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isChargingAttack = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isHoldingAshOfWar = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isRipostable = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isBeingRiposted = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Stats")]
    public NetworkVariable<int> level = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> vigor = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> mind = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> endurance = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> strength = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> dexterity = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> intelligence = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> faith = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> arcane = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Stats Modifiers")]
    public NetworkVariable<int> strengthModifiers = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);


    [Header("Resources")]
    public NetworkVariable<float> currentStamina = new NetworkVariable<float>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> maxStamina = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentHealth = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> maxHealth = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> currentFocusPoints = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> maxFocus = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    protected virtual void Awake()
    {
        character = GetComponent<CharacterManager>();
    }

    public virtual void CheckHP(int oldValue, int newValue)
    {
        if (!character.IsOwner || character.isDead.Value)
            return;

        if (currentHealth.Value <= 0)
        {
            character.isDead.Value = true;
            StartCoroutine(character.ProcessDeathEvent());
        }

        if (currentHealth.Value >= maxHealth.Value)
        {
            currentHealth.Value = maxHealth.Value;
        }
    }

    public virtual void CheckFP(int oldValue, int newValue)
    {
        if (!character.IsOwner)
            return;

        if (currentFocusPoints.Value >= maxFocus.Value)
        {
            currentFocusPoints.Value = maxFocus.Value;
        }
    }

    public void OnLockOnTargetIDChange(ulong oldID, ulong newID)
    {
        if (IsOwner)
            return;

        var candidate = NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(newID, out var target)
            ? target.GetComponent<CharacterManager>()
            : null;
        character.characterCombatManager.currentTarget = character.CanTargetEnemy(candidate) ? candidate : null;
    }

    public void OnIsLockOnChanged(bool old, bool isLockedOn)
    {
        if (!isLockedOn)
        {
            character.characterCombatManager.currentTarget = null;

            if (IsOwner && PlayerCamera.instance != null)
            {
                PlayerCamera.instance.SetLockOnCameraHeight();
            }
        }
    }

    public void OnIsChargingAttackChanged(bool old, bool newStatus)
    {
        character.animator.SetBool("isChargingAttack", isChargingAttack.Value);
    }

    public void OnIsHoldingAshOfWarChanged(bool old, bool newStatus)
    {
        character.animator.SetBool("isHoldingAshOfWar", isHoldingAshOfWar.Value);
    }

    public void OnIsMovingChanged(bool old, bool newStatus)
    {
        character.animator.SetBool("isMoving", isMoving.Value);
    }

    public void OnIsActiveChanged(bool old, bool newStatus)
    {
        gameObject.SetActive(isActive.Value);
    }

    public virtual void OnIsBlockingChanged(bool old, bool isLockedOn)
    {
        character.animator.SetBool("isBlocking", isBlocking.Value);
    }

    public virtual void OnIsDeadChanged(bool old, bool newStatus)
    {
        if (!newStatus && character.characterSoundFXManager)
            character.characterSoundFXManager.ResetDeathSFX();

        character.characterCombatManager.CloseAllDamageColliders();
        character.animator.SetBool("isDead", character.isDead.Value);
    }

    #region Cancel All Attempted Actions (FX, Animations, etc.)
    [ServerRpc]
    public void DestoryAllAttemptedActionsServerRpc()
    {
        if (IsServer)
        {
            DestoryAllAttemptedActionsClientRpc();
        }
    }

    // 清理所有尝试中的动作特效（普通方法，不是 RPC，可以在子类 override 里安全调用）
    protected void ClearAllAttemptedActionsFX()
    {
        if (character.characterEffectsManager.activeQuickSlotItemFX != null)
        {
            Destroy(character.characterEffectsManager.activeQuickSlotItemFX.gameObject);
            character.characterEffectsManager.activeQuickSlotItemFX = null;
        }

        if (character.characterEffectsManager.activeSpellWarmUpFX != null)
        {
            Destroy(character.characterEffectsManager.activeSpellWarmUpFX.gameObject);
            character.characterEffectsManager.activeSpellWarmUpFX = null;
        }

        if (character.characterEffectsManager.activeProjectileFX != null)
        {
            Destroy(character.characterEffectsManager.activeProjectileFX.gameObject);
            character.characterEffectsManager.activeProjectileFX = null;
        }
    }

    [ClientRpc]
    public virtual void DestoryAllAttemptedActionsClientRpc()
    {
        ClearAllAttemptedActionsFX();
    }
    #endregion

    #region Action Animation
    [ServerRpc]
    public void NotifyTheServerOfActionAnimationServerRpc(ulong clientId, string animationName, bool applyRootMotion)
    {
        if (IsServer)
        {
            PlayActionAnimationForAllClientsClientRpc(clientId, animationName, applyRootMotion);
        }
    }

    [ClientRpc]
    public void PlayActionAnimationForAllClientsClientRpc(ulong clientId, string animationName, bool applyRootMotion)
    {
        if (clientId != NetworkManager.Singleton.LocalClientId)
        {
            PerformActionAnimationFromServer(animationName, applyRootMotion);
        }
    }

    public void PerformActionAnimationFromServer(string animationName, bool applyRootMotion)
    {
        character.characterAnimatorManager.applyRootMotion = applyRootMotion;
        character.animator.CrossFade(animationName, 0.2f);
    }
    #endregion

    #region Action Animation Instant
    [ServerRpc]
    public void NotifyTheServerOfActionAnimationInstantlyServerRpc(ulong clientId, string animationName, bool applyRootMotion)
    {
        if (IsServer)
        {
            PlayActionAnimationInstantlyForAllClientsClientRpc(clientId, animationName, applyRootMotion);
        }
    }

    [ClientRpc]
    public void PlayActionAnimationInstantlyForAllClientsClientRpc(ulong clientId, string animationName, bool applyRootMotion)
    {
        if (clientId != NetworkManager.Singleton.LocalClientId)
        {
            PerformActionAnimationInstantlyFromServer(animationName, applyRootMotion);
        }
    }

    public void PerformActionAnimationInstantlyFromServer(string animationName, bool applyRootMotion)
    {
        character.characterAnimatorManager.applyRootMotion = applyRootMotion;
        character.animator.Play(animationName);
    }
    #endregion

    #region Attack Animation
    [ServerRpc]
    public void NotifyTheServerOfAttackActionAnimationServerRpc(ulong clientId, string animationName, bool applyRootMotion, float fixedTransitionDuration, int weaponId)
    {
        if (IsServer)
        {
            PlayAttackActionAnimationForAllClientsClientRpc(clientId, animationName, applyRootMotion, fixedTransitionDuration, weaponId);
        }
    }

    [ClientRpc]
    public void PlayAttackActionAnimationForAllClientsClientRpc(ulong clientId, string animationName, bool applyRootMotion, float fixedTransitionDuration, int weaponId)
    {
        if (clientId != NetworkManager.Singleton.LocalClientId)
        {
            if (fixedTransitionDuration >= 0f && character is PlayerManager &&
                WorldItemDatabase.instance.GetWeaponByID(weaponId) is WeaponItem weapon)
            {
                character.characterAnimatorManager.UpdateAnimatorController(weapon.weaponAnimator);
            }

            PerformAttackActionAnimationFromServer(animationName, applyRootMotion, fixedTransitionDuration);
        }
    }

    public void PerformAttackActionAnimationFromServer(string animationName, bool applyRootMotion, float fixedTransitionDuration)
    {
        character.characterAnimatorManager.applyRootMotion = applyRootMotion;
        character.characterAnimatorManager.CrossFadeAttack(animationName, fixedTransitionDuration);
    }
    #endregion

    #region Damage
    private bool CanApplyHit(ulong targetId, ulong attackerId)
    {
        var objects = NetworkManager.SpawnManager.SpawnedObjects;
        return objects.TryGetValue(targetId, out var target)
            && objects.TryGetValue(attackerId, out var attacker)
            && attacker.TryGetComponent(out CharacterManager source)
            && source.CanTargetEnemy(target.GetComponent<CharacterManager>());
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void NotifyTheServerOfCharacterDamageServerRpc(
        ulong damageCharacterID, ulong charcterCausingDamageID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float angleHitFrom,
        float poiseDamage,
        float contactPointX,
        float contactPointY,
        float contactPointZ,
        int weaponClass = -1,
        int impactOverride = -1)
    {
        if (IsServer && CanApplyHit(damageCharacterID, charcterCausingDamageID))
        {
            NotifyTheServerOfCharacterDamageClientRpc(damageCharacterID, charcterCausingDamageID, physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage, angleHitFrom, poiseDamage, contactPointX, contactPointY, contactPointZ, weaponClass, impactOverride);
        }
    }

    [ClientRpc]
    public void NotifyTheServerOfCharacterDamageClientRpc(
        ulong damageCharacterID,
        ulong charcterCausingDamageID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float angleHitFrom,
        float poiseDamage,
        float contactPointX,
        float contactPointY,
        float contactPointZ,
        int weaponClass = -1,
        int impactOverride = -1)
    {
        ProcessCharacterDamageFromServer(damageCharacterID, charcterCausingDamageID, physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage, angleHitFrom, poiseDamage, contactPointX, contactPointY, contactPointZ, weaponClass, impactOverride);
    }

    public void ProcessCharacterDamageFromServer(
        ulong damageCharacterID,
        ulong charcterCausingDamageID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float angleHitFrom,
        float poiseDamage,
        float contactPointX,
        float contactPointY,
        float contactPointZ,
        int weaponClass = -1,
        int impactOverride = -1)
    {
        CharacterManager damageCharacter = NetworkManager.SpawnManager.SpawnedObjects[damageCharacterID].GetComponent<CharacterManager>();
        CharacterManager characterCausingDamage = NetworkManager.SpawnManager.SpawnedObjects[charcterCausingDamageID].GetComponent<CharacterManager>();
        TakeDamageEffect damageEffect = Instantiate(WorldCharacterEffectsManager.instance.takeDamageEffect);

        damageEffect.physicalDamage = physicalDamage;
        damageEffect.magicalDamage = magicalDamage;
        damageEffect.fireDamage = fireDamage;
        damageEffect.holyDamage = holyDamage;
        damageEffect.lightningDamage = lightningDamage;
        damageEffect.characterCausingDamage = characterCausingDamage;
        damageEffect.poiseDamage = poiseDamage;
        damageEffect.angleHitFrom = angleHitFrom;
        damageEffect.contactPoint = new Vector3(contactPointX, contactPointY, contactPointZ);

        damageEffect.impactType = (weaponClass == -1) ?
                        (int)WorldUtilityManager.instance.CalculateImpactTypeBasedOnPoiseDamage((int)poiseDamage)
                        : (int)WorldUtilityManager.instance.CalculateImpactTypeBasedOnWeaponClass((WeaponClass)weaponClass);
        damageEffect.impactType = (impactOverride != -1) ? impactOverride : damageEffect.impactType;

        damageCharacter.characterEffectsManager.ProcessInstantEffect(damageEffect);
    }


    // All attack types submit blocked hits through the attacker's owning peer.
    public void RequestBlockedDamage(CharacterManager attacker,
        float physicalDamage, float magicalDamage, float fireDamage, float holyDamage, float lightningDamage,
        float poiseDamage, float staminaCost, float angleHitFrom, Vector3 contactPoint)
    {
        if (attacker == null || !attacker.IsOwner || !attacker.IsSpawned || !IsSpawned)
            return;

        NotifyTheServerOfBlockedDamageServerRpc(attacker.NetworkObjectId,
            physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage,
            poiseDamage, staminaCost, angleHitFrom, contactPoint);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void NotifyTheServerOfBlockedDamageServerRpc(ulong attackerID,
        float physicalDamage, float magicalDamage, float fireDamage, float holyDamage, float lightningDamage,
        float poiseDamage, float staminaCost, float angleHitFrom, Vector3 contactPoint,
        RpcParams rpcParams = default)
    {
        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(attackerID, out NetworkObject attackerObject)
            || attackerObject.OwnerClientId != rpcParams.Receive.SenderClientId
            || attackerObject == NetworkObject
            || !character.CanTargetEnemy(attackerObject.GetComponent<CharacterManager>()))
            return;

        NotifyTheClientsOfBlockedDamageClientRpc(attackerID,
            physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage,
            poiseDamage, staminaCost, angleHitFrom, contactPoint);
    }

    [ClientRpc]
    private void NotifyTheClientsOfBlockedDamageClientRpc(ulong attackerID,
        float physicalDamage, float magicalDamage, float fireDamage, float holyDamage, float lightningDamage,
        float poiseDamage, float staminaCost, float angleHitFrom, Vector3 contactPoint)
    {
        if (character == null || character.isDead.Value || character.characterNetworkManager.isInvulnerable.Value
            || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(attackerID, out NetworkObject attackerObject))
            return;

        TakeBlockedDamageEffect damageEffect = Instantiate(WorldCharacterEffectsManager.instance.takeBlockedDamageEffect);
        damageEffect.characterCausingDamage = attackerObject.GetComponent<CharacterManager>();
        damageEffect.physicalDamage = physicalDamage;
        damageEffect.magicalDamage = magicalDamage;
        damageEffect.fireDamage = fireDamage;
        damageEffect.holyDamage = holyDamage;
        damageEffect.lightningDamage = lightningDamage;
        damageEffect.poiseDamage = poiseDamage;
        damageEffect.staminaCost = staminaCost;
        damageEffect.angleHitFrom = angleHitFrom;
        damageEffect.contactPoint = contactPoint;
        character.characterEffectsManager.ProcessInstantEffect(damageEffect);
    }

    // Riposte
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void NotifyTheServerOfRiposteServerRpc(
        ulong damageCharacterID,
        ulong charcterCausingDamageID,
        string criticalDamageAnimation,
        int weaponID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float poiseDamage)
    {
        if (IsServer && CanApplyHit(damageCharacterID, charcterCausingDamageID))
        {
            NotifyTheServerOfRiposteClientRpc(damageCharacterID, charcterCausingDamageID, criticalDamageAnimation, weaponID, physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage, poiseDamage);
        }
    }

    [ClientRpc]
    public void NotifyTheServerOfRiposteClientRpc(ulong damageCharacterID,
        ulong charcterCausingDamageID,
        string criticalDamageAnimation,
        int weaponID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float poiseDamage)
    {
        ProcessRiposteFromServer(damageCharacterID, charcterCausingDamageID, criticalDamageAnimation, weaponID, physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage, poiseDamage);
    }

    public void ProcessRiposteFromServer(ulong damageCharacterID,
        ulong charcterCausingDamageID,
        string criticalDamageAnimation,
        int weaponID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float poiseDamage)
    {
        CharacterManager damageCharacter = NetworkManager.SpawnManager.SpawnedObjects[damageCharacterID].GetComponent<CharacterManager>();
        CharacterManager characterCausingDamage = NetworkManager.SpawnManager.SpawnedObjects[charcterCausingDamageID].GetComponent<CharacterManager>();
        WeaponItem weapon = WorldItemDatabase.instance.GetWeaponByID(weaponID);

        TakeCriticalDamageEffect damageEffect = Instantiate(WorldCharacterEffectsManager.instance.takeCriticalDamageEffect);

        if (damageCharacter.IsOwner)
        {
            damageCharacter.characterNetworkManager.isBeingRiposted.Value = true;
            if (damageCharacter.characterNetworkManager is AICharacterNetworkManager enemyNetwork)
                enemyNetwork.SetPendingCriticalDeathState(backstab: false);
        }

        damageEffect.physicalDamage = physicalDamage;
        damageEffect.magicalDamage = magicalDamage;
        damageEffect.fireDamage = fireDamage;
        damageEffect.holyDamage = holyDamage;
        damageEffect.lightningDamage = lightningDamage;
        damageEffect.characterCausingDamage = characterCausingDamage;

        damageEffect.poiseDamage = poiseDamage;

        damageCharacter.characterEffectsManager.ProcessInstantEffect(damageEffect);

        if (damageCharacter.IsOwner)
            damageCharacter.characterAnimatorManager.PlayerTargetActionAnimationInstantly(criticalDamageAnimation, true);

        StartCoroutine(characterCausingDamage.characterCombatManager.ForceMoveEnemyCharacterToRipostePosition
        (damageCharacter, WorldUtilityManager.instance.GetRipostingPositionBasedOnWeaponClass(weapon.weaponClass)));
    }

    // Backstab
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void NotifyTheServerOfBackstabServerRpc(
        ulong damageCharacterID,
        ulong charcterCausingDamageID,
        string criticalDamageAnimation,
        int weaponID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float poiseDamage)
    {
        if (IsServer && CanApplyHit(damageCharacterID, charcterCausingDamageID))
        {
            NotifyTheServerOfBackstabClientRpc(damageCharacterID, charcterCausingDamageID, criticalDamageAnimation, weaponID, physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage, poiseDamage);

            if (WorldAIManager.instance != null)
            {
                WorldAIManager.instance.ForceAllAIToReevaluateTargets();
            }
        }
    }

    [ClientRpc]
    public void NotifyTheServerOfBackstabClientRpc(ulong damageCharacterID,
        ulong charcterCausingDamageID,
        string criticalDamageAnimation,
        int weaponID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float poiseDamage)
    {
        ProcessBackstabFromServer(damageCharacterID, charcterCausingDamageID, criticalDamageAnimation, weaponID, physicalDamage, magicalDamage, fireDamage, holyDamage, lightningDamage, poiseDamage);
    }

    public void ProcessBackstabFromServer(ulong damageCharacterID,
        ulong charcterCausingDamageID,
        string criticalDamageAnimation,
        int weaponID,
        float physicalDamage,
        float magicalDamage,
        float fireDamage,
        float holyDamage,
        float lightningDamage,
        float poiseDamage)
    {
        CharacterManager damageCharacter = NetworkManager.SpawnManager.SpawnedObjects[damageCharacterID].GetComponent<CharacterManager>();
        CharacterManager characterCausingDamage = NetworkManager.SpawnManager.SpawnedObjects[charcterCausingDamageID].GetComponent<CharacterManager>();
        WeaponItem weapon = WorldItemDatabase.instance.GetWeaponByID(weaponID);

        TakeCriticalDamageEffect damageEffect = Instantiate(WorldCharacterEffectsManager.instance.takeCriticalDamageEffect);

        if (damageCharacter.IsOwner)
        {
            damageCharacter.characterNetworkManager.isBeingRiposted.Value = true;
            if (damageCharacter.characterNetworkManager is AICharacterNetworkManager enemyNetwork)
                enemyNetwork.SetPendingCriticalDeathState(backstab: true);
        }

        damageEffect.physicalDamage = physicalDamage;
        damageEffect.magicalDamage = magicalDamage;
        damageEffect.fireDamage = fireDamage;
        damageEffect.holyDamage = holyDamage;
        damageEffect.lightningDamage = lightningDamage;
        damageEffect.characterCausingDamage = characterCausingDamage;

        damageEffect.poiseDamage = poiseDamage;

        damageCharacter.characterEffectsManager.ProcessInstantEffect(damageEffect);

        if (damageCharacter.IsOwner)
            damageCharacter.characterAnimatorManager.PlayerTargetActionAnimationInstantly(criticalDamageAnimation, true);

        StartCoroutine(characterCausingDamage.characterCombatManager.ForceMoveEnemyCharacterToBackstabPosition
        (damageCharacter, WorldUtilityManager.instance.GetBackstabbingPositionBasedOnWeaponClass(weapon.weaponClass)));
    }

    #endregion

    [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Owner)]
    public void PlayMaleniaPingHitRpc(string stateName)
    {
        if (character.characterAnimatorManager is AIMaleniaCharacterAnimatorManager maleniaAnimator)
            maleniaAnimator.PlayPingHitLocally(stateName);
    }

    #region Parry
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void NotifyTheServerOfCharacterParriedServerRpc(ulong charcterCausingDamageID)
    {
        if (IsServer)
        {
            NotifyTheServerOfCharacterParriedClientRpc(charcterCausingDamageID);
        }
    }

    [ClientRpc]
    private void NotifyTheServerOfCharacterParriedClientRpc(ulong charcterCausingDamageID)
    {
        ProcessCharacterParriedFromServer(charcterCausingDamageID);
    }

    private void ProcessCharacterParriedFromServer(ulong charcterCausingDamageID)
    {
        CharacterManager characterCausingDamage = NetworkManager.SpawnManager.SpawnedObjects[charcterCausingDamageID].gameObject.GetComponent<CharacterManager>();

        if (characterCausingDamage == null)
            return;

        if (characterCausingDamage.IsOwner)
        {

            characterCausingDamage.characterAnimatorManager.PlayerTargetActionAnimationInstantly("Parried_01", true);
        }
    }

    #endregion

}
