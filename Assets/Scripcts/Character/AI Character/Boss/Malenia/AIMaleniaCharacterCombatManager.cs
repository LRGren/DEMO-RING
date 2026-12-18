using Unity.Netcode;
using UnityEngine;

public class AIMaleniaCharacterCombatManager : AIBossCharacterCombatManager
{
    AIMaleniaCharacterManager malenia;
    private CharacterManager targetBeforeCritical;
    private CharacterManager criticalAttacker;

    [Header("Attack Sounds")]
    [SerializeField] private AudioClip[] attackWhooshes;

    [Header("Trail")]
    [SerializeField] private TrailRenderer swordTrail;

    [Header("Distance Band")]
    public DistanceType currentDistanceBand = DistanceType.Far;
    float lastDistance = Mathf.Infinity;
    [SerializeField] private float range = .3f;
    [SerializeField] private float pointBlankDistance = 1.5f;
    [SerializeField] private float nearDistance = 3f;
    [SerializeField] private float midDistance = 6f;

    [Header("Grab")]
    [SerializeField] private Transform grabCheckTransform;
    [SerializeField] private Transform grabVictimAnchor;
    [SerializeField] private Vector3 grabHandContactOffset = new Vector3(-0.1454f, 0.1503f, 0.0163f);
    [SerializeField] private Vector3 grabBladeContactOffset = new Vector3(0f, 0.29f, 0.01f);

    private static readonly int ThrowStartStateHash = Animator.StringToHash("Malenia_Throw_Start");
    private const float GrabWindowEndNormalizedTime = 0.57f;
    private const string ThrowEndState = "Malenia_Throw_End";
    private const string ThrownState = "Threw_By_Malenia_01";
    private const float ThrowEndClipFrames = 173f;
    private const float HandReleaseFrame = 29f;
    private const float BladeCatchStartFrame = 62f;
    private const float BladeCatchFullFrame = 66f;
    private const float BladeReleaseFrame = 121f;

    private bool grabWindowOpen;
    private PlayerManager throwVictim;
    private uint throwSequence;
    private bool throwDamageApplied;
    private int throwRequestFrame;

    private PlayerManager grabbedPlayer;
    private uint localThrowSequence;
    private bool localThrowDamageApplied;
    private Transform grabbedNeck;
    private Transform grabbedChest;
    private float grabStateDeadline;
    private bool grabStatesStarted;
    private Vector3 bladeCatchOffset;
    private Vector3 contactOffset;
    private bool catchingOnBlade;

    [Header("BOSS03 Damage Colliders")]
    [SerializeField] private BOSS03DamageCollider swordDamageCollider;
    [SerializeField] private BOSS03DamageCollider kick01DamageCollider;
    [SerializeField] private BOSS03DamageCollider kick02DamageCollider;
    [SerializeField] private BOSS03DamageCollider bodyDamageCollider;
    [SerializeField] private BOSS03DamageCollider aerialFlurry_DamageCollider;

    [Header("BOSS03 Attack Damage")]
    public bool canCombo = false;
    public bool attackInterrupted = false;
    public bool canInterruptAttack = false;
    [SerializeField] private int baseDamage = 50;
    [SerializeField] private float basePoiseDamage = 25;
    [SerializeField] private float katanaAttackModifier = 1f;
    [SerializeField] private float rapidSlashAttackModifier = 0.6f;
    [SerializeField, Min(0f)] private float throwDamageModifier = 1.6f;
    [SerializeField] private float bodyAttackModifier = 1f;
    [SerializeField] private float kickAttackModifier = 1f;
    [SerializeField] private float aerialFlurry_Modifier = 1f;

    public bool IsInAttackState => malenia.currentState == malenia.attack;

    protected override bool CanTriggerStanceBreak => !IsInAttackState;

    public override bool CanBeBackstabbed => !characterManager.isDead.Value
        && (base.CanBeBackstabbed || characterManager.characterNetworkManager.isRipostable.Value);

    override protected void Awake()
    {
        base.Awake();

        malenia = GetComponent<AIMaleniaCharacterManager>();
    }

    protected override void Update()
    {
        base.Update();

        RestoreTargetAfterCritical();
        ChangeDistanceBand();
    }

    public void TryGrabPlayer()
    {
        if (!malenia.IsServer || !IsLiveTarget(malenia) || throwVictim != null ||
            grabCheckTransform == null || grabVictimAnchor == null)
            return;

        grabWindowOpen = true;
    }

    private void CheckGrabWindow(AnimatorStateInfo attackState)
    {
        if (!IsLiveTarget(malenia) || malenia.characterNetworkManager.isBeingRiposted.Value ||
            attackState.shortNameHash != ThrowStartStateHash ||
            attackState.normalizedTime >= GrabWindowEndNormalizedTime)
        {
            grabWindowOpen = false;
            return;
        }

        var colliders = Physics.OverlapSphere(grabCheckTransform.position, 1f, WorldUtilityManager.instance.GetCharacterLayers());
        foreach (var collider in colliders)
        {
            var player = collider.GetComponentInParent<PlayerManager>();
            if (!IsLiveTarget(player) || !malenia.CanTargetEnemy(player) || player.playerNetworkManager.isInvulnerable.Value ||
                player.playerNetworkManager.isBeingRiposted.Value)
                continue;

            grabWindowOpen = false;
            StartGrab(player);
            break;
        }
    }

    private void StartGrab(PlayerManager player)
    {
        throwVictim = player;
        throwSequence++;
        throwDamageApplied = false;
        throwRequestFrame = Time.frameCount;

        var facing = Vector3.ProjectOnPlane(-malenia.transform.forward, Vector3.up);
        var rotation = Quaternion.LookRotation(facing, Vector3.up);
        malenia.characterAnimatorManager.PlayerTargetActionAnimationInstantly(ThrowEndState, true);
        player.playerNetworkManager.BeginMaleniaThrowRpc(
            new NetworkObjectReference(malenia.NetworkObject), throwSequence, grabVictimAnchor.position, rotation);
    }

    public void BeginLocalGrab(PlayerManager player, uint sequence, Vector3 position, Quaternion rotation)
    {
        if (!IsLiveTarget(player) || !player.IsOwner || (grabbedPlayer == player && localThrowSequence == sequence))
            return;

        grabbedPlayer = player;
        localThrowSequence = sequence;
        localThrowDamageApplied = false;
        grabbedNeck = player.animator.isHuman ? player.animator.GetBoneTransform(HumanBodyBones.Neck) : null;
        grabbedChest = player.animator.isHuman ? player.animator.GetBoneTransform(HumanBodyBones.Chest) : null;
        grabStateDeadline = Time.unscaledTime + 1f;
        grabStatesStarted = false;
        contactOffset = Vector3.zero;
        catchingOnBlade = false;

        player.transform.SetPositionAndRotation(position, rotation);
        player.characterAnimatorManager.PlayerTargetActionAnimationInstantly(ThrownState, true);
    }

    public void ApplyThrowDamage()
    {
        if (!malenia.IsServer || !IsLiveTarget(malenia) || !IsLiveTarget(throwVictim) || attackInterrupted || throwDamageApplied)
            return;

        throwDamageApplied = true;
        int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * throwDamageModifier));
        throwVictim.playerNetworkManager.ApplyMaleniaThrowDamageRpc(
            new NetworkObjectReference(malenia.NetworkObject), throwSequence, damage);
    }

    public void ApplyLocalThrowDamage(PlayerManager player, uint sequence, int damage)
    {
        if (grabbedPlayer != player || localThrowSequence != sequence || localThrowDamageApplied ||
            !IsLiveTarget(player) || !player.IsOwner)
            return;

        localThrowDamageApplied = true;
        var network = player.playerNetworkManager;
        network.currentHealth.Value = Mathf.Max(0, network.currentHealth.Value - damage);
        Vector3 hitPoint = grabbedChest != null ? grabbedChest.position : player.transform.position;
        player.characterEffectsManager.PlayCriticalBloodSplatterVFX(hitPoint);
        player.characterSoundFXManager.PlaySoundFX(WorldSoundFXManager.instance.throwImpactSFX, randomizePitch: false);
    }

    private void LateUpdate()
    {
        if (!grabWindowOpen && throwVictim == null && grabbedPlayer == null)
            return;

        int bossLayer = malenia.animator.GetLayerIndex("Action Override");
        var bossState = bossLayer >= 0 ? malenia.animator.GetCurrentAnimatorStateInfo(bossLayer) : default;
        if (grabWindowOpen)
        {
            var attackState = bossLayer >= 0 && malenia.animator.IsInTransition(bossLayer)
                ? malenia.animator.GetNextAnimatorStateInfo(bossLayer)
                : bossState;
            CheckGrabWindow(attackState);
        }

        bool bossPlayingThrow = bossLayer >= 0 && bossState.shortNameHash == Animator.StringToHash(ThrowEndState);
        float frame = bossState.normalizedTime * ThrowEndClipFrames;

        if (throwVictim != null && (!IsLiveTarget(malenia) || !IsLiveTarget(throwVictim) ||
            frame >= BladeReleaseFrame && bossPlayingThrow ||
            !bossPlayingThrow && Time.frameCount > throwRequestFrame + 1))
            throwVictim = null;

        if (grabbedPlayer == null)
            return;

        if (!IsLiveTarget(malenia) || !IsLiveTarget(grabbedPlayer) || !grabbedPlayer.IsOwner)
        {
            grabbedPlayer = null;
            return;
        }

        int playerLayer = grabbedPlayer.animator.GetLayerIndex("Action Override");
        bool playerPlayingThrow = playerLayer >= 0 &&
            grabbedPlayer.animator.GetCurrentAnimatorStateInfo(playerLayer).shortNameHash == Animator.StringToHash(ThrownState);
        if (!bossPlayingThrow || !playerPlayingThrow)
        {
            // Boss and victim RPCs are sent on different NetworkObjects.
            if (grabStatesStarted || Time.unscaledTime > grabStateDeadline)
            {
                if (!bossPlayingThrow && playerPlayingThrow)
                    grabbedPlayer.characterAnimatorManager.PlayerTargetActionAnimation(
                        "Empty", false, false, true, true, true, true);

                grabbedPlayer = null;
            }
            return;
        }

        grabStatesStarted = true;
        if (frame >= BladeReleaseFrame)
        {
            grabbedPlayer = null;
            return;
        }

        if (frame < HandReleaseFrame && grabbedNeck != null)
        {
            ApplyThrowContact(grabCheckTransform.TransformPoint(grabHandContactOffset), grabbedNeck.position);
        }
        else if (frame >= BladeCatchStartFrame && grabbedChest != null && swordDamageCollider != null)
        {
            if (!catchingOnBlade)
            {
                bladeCatchOffset = contactOffset;
                catchingOnBlade = true;
            }

            Vector3 bladePoint = swordDamageCollider.transform.TransformPoint(grabBladeContactOffset);
            float blend = Mathf.InverseLerp(BladeCatchStartFrame, BladeCatchFullFrame, frame);
            ApplyThrowContact(bladePoint, grabbedChest.position, Mathf.SmoothStep(0f, 1f, blend));
        }
    }

    private void ApplyThrowContact(Vector3 contactPoint, Vector3 victimBonePosition, float weight = 1f)
    {
        Vector3 targetOffset = contactOffset + contactPoint - victimBonePosition;
        Vector3 nextOffset = Vector3.Lerp(bladeCatchOffset, targetOffset, weight);
        grabbedPlayer.transform.position += nextOffset - contactOffset;
        contactOffset = nextOffset;
    }

    public void RememberCriticalAttacker(CharacterManager attacker)
    {
        targetBeforeCritical = currentTarget;
        criticalAttacker = attacker;
        DestoryAllAttemptedActions();
    }

    private void RestoreTargetAfterCritical()
    {
        if (!malenia.IsSpawned || !malenia.IsOwner ||
            (targetBeforeCritical == null && criticalAttacker == null))
            return;

        if (!malenia.isDead.Value)
        {
            if (malenia.characterNetworkManager.isBeingRiposted.Value || malenia.isPerformingAction)
                return;

            if (!IsLiveTarget(currentTarget))
            {
                CharacterManager target = IsLiveTarget(targetBeforeCritical) ? targetBeforeCritical : criticalAttacker;
                SetTarget(IsLiveTarget(target) ? target : null);
            }
        }

        targetBeforeCritical = null;
        criticalAttacker = null;
    }

    private static bool IsLiveTarget(CharacterManager target)
    {
        return target != null && target.IsSpawned && !target.isDead.Value;
    }

    public override void ResetCombatForRespawn()
    {
        targetBeforeCritical = null;
        criticalAttacker = null;
        grabWindowOpen = false;
        throwVictim = null;
        grabbedPlayer = null;
        currentDistanceBand = DistanceType.Far;
        lastDistance = Mathf.Infinity;
        base.ResetCombatForRespawn();
    }

    public override void CloseAllDamageColliders()
    {
        base.CloseAllDamageColliders();
        DisableDamageCollider();
    }

    public void PlayMaleniaStanceBreakSound(AnimationEvent animationEvent)
    {
        if (animationEvent.isFiredByAnimator &&
            animationEvent.animatorStateInfo.shortNameHash == Animator.StringToHash("Stance_Break_01"))
        {
            malenia.characterSoundFXManager.PlayStanceBreakSFX();
        }
    }

    public void PlayAttackWhoosh()
    {
        if (attackWhooshes == null || attackWhooshes.Length == 0)
            return;

        var clip = WorldSoundFXManager.instance.ChooseRandomSFXFromArray(attackWhooshes);
        malenia.characterSoundFXManager.PlaySoundFX(clip, 0.4f);
    }

    public override void DestoryAllAttemptedActions()
    {
        grabWindowOpen = false;
        base.DestoryAllAttemptedActions();

        if (malenia.currentState == malenia.attack)
        {
            CloseInterruptWindow();
            canCombo = false;
            DisableDamageCollider();
            attackInterrupted = true;
        }
    }

    public DistanceType GetDistanceBand(float distance)
    {
        if (currentDistanceBand == DistanceType.Far)
        {
            if (distance <= midDistance - range)
            {
                return DistanceType.Mid;
            }
        }
        else if (currentDistanceBand == DistanceType.Mid)
        {
            if (distance >= midDistance + range)
            {
                return DistanceType.Far;
            }
            else if (distance <= nearDistance - range)
            {
                return DistanceType.Near;
            }
        }
        else if (currentDistanceBand == DistanceType.Near)
        {
            if (distance >= nearDistance + range)
            {
                return DistanceType.Mid;
            }
            else if (distance <= pointBlankDistance - range)
            {
                return DistanceType.PointBlank;
            }
        }
        else if (currentDistanceBand == DistanceType.PointBlank)
        {
            if (distance >= pointBlankDistance + range)
            {
                return DistanceType.Near;
            }
        }
        return currentDistanceBand;
    }

    public void ChangeDistanceBand()
    {
        if (currentTarget != null)
        {
            var type = GetDistanceBand(distanceFromTarget);
            if (type != currentDistanceBand)
            {
                currentDistanceBand = type;
                lastDistance = distanceFromTarget;

                // Debug.Log($"Distance Band changed to: {type}");
            }
        }
    }

    public void SetKatanaDamage()
    {
        swordDamageCollider.physicalDamage = baseDamage * katanaAttackModifier;
        swordDamageCollider.poiseDamage = basePoiseDamage * katanaAttackModifier;
    }

    public void SetRapidSlashDamage()
    {
        swordDamageCollider.physicalDamage = baseDamage * rapidSlashAttackModifier;
        swordDamageCollider.poiseDamage = basePoiseDamage * rapidSlashAttackModifier;
    }

    public void SetKick01Damage()
    {
        kick01DamageCollider.physicalDamage = baseDamage * kickAttackModifier;
        kick01DamageCollider.poiseDamage = basePoiseDamage * kickAttackModifier;
    }

    public void SetKick02Damage()
    {
        kick02DamageCollider.physicalDamage = baseDamage * kickAttackModifier;
        kick02DamageCollider.poiseDamage = basePoiseDamage * kickAttackModifier;
    }

    public void SetBodyDamage()
    {
        bodyDamageCollider.physicalDamage = baseDamage * bodyAttackModifier;
        bodyDamageCollider.poiseDamage = basePoiseDamage * bodyAttackModifier;
    }

    public void SetAerialFlurry_Damage()
    {
        aerialFlurry_DamageCollider.physicalDamage = baseDamage * aerialFlurry_Modifier;
        aerialFlurry_DamageCollider.poiseDamage = basePoiseDamage * aerialFlurry_Modifier;
    }

    public void EnableSwordDamageCollider()
    {
        EnableSwordHit(ImpactType.LongStagger);
    }

    public void EnableLightSwordDamageCollider()
    {
        EnableSwordHit(ImpactType.ShortStagger);
    }

    public void EnableKnockdownSwordDamageCollider()
    {
        EnableSwordHit(ImpactType.Knockdown);
    }

    private void EnableSwordHit(ImpactType impact)
    {
        if (attackInterrupted)
            return;
        swordTrail.Clear();
        swordTrail.emitting = true;
        swordDamageCollider.HitImpact = impact;
        swordDamageCollider.EnableDamageCollider();
        PlayAttackWhoosh();
    }

    public void EnableKick01DamageCollider()
    {
        if (attackInterrupted)
            return;

        kick01DamageCollider.EnableDamageCollider();
        PlayAttackWhoosh();
    }

    public void EnableKick02DamageCollider()
    {
        if (attackInterrupted)
            return;

        kick02DamageCollider.EnableDamageCollider();
        PlayAttackWhoosh();
    }

    public void EnableBodyDamageCollider()
    {
        if (attackInterrupted)
            return;
        swordTrail.Clear();
        swordTrail.emitting = true;
        bodyDamageCollider.EnableDamageCollider();
        PlayAttackWhoosh();
    }

    public void EnableAerialFlurry_DamageCollider()
    {
        EnableAerialFlurryHit(ImpactType.LongStagger);
    }

    public void EnableKnockdownAerialFlurryDamageCollider()
    {
        EnableAerialFlurryHit(ImpactType.Knockdown);
    }

    private void EnableAerialFlurryHit(ImpactType impact)
    {
        if (attackInterrupted)
            return;

        swordTrail.Clear();
        swordTrail.emitting = true;
        aerialFlurry_DamageCollider.HitImpact = impact;
        aerialFlurry_DamageCollider.EnableDamageCollider();
        PlayAttackWhoosh();
    }

    public void DisableDamageCollider()
    {
        if (swordDamageCollider)
            swordDamageCollider.DisableDamageCollider();
        if (kick01DamageCollider)
            kick01DamageCollider.DisableDamageCollider();
        if (kick02DamageCollider)
            kick02DamageCollider.DisableDamageCollider();
        if (bodyDamageCollider)
            bodyDamageCollider.DisableDamageCollider();
        if (aerialFlurry_DamageCollider)
            aerialFlurry_DamageCollider.DisableDamageCollider();

        swordTrail.Clear();
        swordTrail.emitting = false;
    }

    public override void PivotTowardsTarget(AICharacterManager aiCharacter)
    {
        if (aiCharacter.isPerformingAction)
            return;

        // --- 右转逻辑 (正数) ---
        if (viewableAngle > 60f && viewableAngle <= 110f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_90", true);
        }
        else if (viewableAngle > 150f && viewableAngle <= 180f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_180", true);
        }

        // --- 左转逻辑 (负数) ---
        else if (viewableAngle < -60f && viewableAngle >= -110f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_90", true);
        }
        else if (viewableAngle < -150f && viewableAngle >= -180f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_180", true);
        }
    }

    public void OpenComboWindow()
    {
        if (attackInterrupted || malenia.currentState != malenia.attack)
            return;
        canCombo = true;
    }

    public override bool CanPlayInterruptAnimation()
    {
        return malenia.currentState != malenia.attack || canInterruptAttack;
    }

    public void OpenInterruptWindow()
    {
        if (!attackInterrupted && malenia.currentState == malenia.attack)
            canInterruptAttack = true;
    }

    public void CloseInterruptWindow()
    {
        canInterruptAttack = false;
    }

}
