using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Character Effects/Instant Effects/Take Damage")]
public class TakeDamageEffect : InstantCharacterEffect
{
    [Header("Character Causing Damage")]
    public CharacterManager characterCausingDamage;

    [Header("Damage Impact Type")]
    public int impactType = -1;

    [Header("Damage")]
    public float physicalDamage = 0;
    public float magicalDamage = 0;
    public float fireDamage = 0;
    public float lightningDamage = 0;
    public float holyDamage = 0;

    [Header("Final Damage")]
    protected int finalDamageDealt = 0;

    [Header("Poise")]
    public float poiseDamage = 0;//削韧
    public bool poiseIsBroken = false;

    //TODO:BUILD UP EFFECTS

    [Header("Animation")]
    public bool playDamageAnimation = true;
    public bool manuallySelectDamageAnimation = false;
    public string damageAnimation = "";

    [Header("Sound FX")]
    public bool willPlaySoundFX = true;
    public AudioClip elementalDamageSoundFX;

    [Header("Direction Damage Taken From")]
    public float angleHitFrom;//决定受击后的方向
    public Vector3 contactPoint;//生成BLOOD FX的粒子效果的位置

    public override void ProcessEffect(CharacterManager character)
    {
        if (character.characterNetworkManager.isInvulnerable.Value)
        {
            //Debug.Log("Character is Invulnerable, No Damage Taken");
            return;
        }

        base.ProcessEffect(character);

        //如果角色死了 无需继续计算
        if (character.isDead.Value)
            return;

        //计算伤害
        CalculteDamage(character);
        CalculateStanceDamage(character);

        //确认受击方向
        PlayDirectionalBasedDamageAnimation(character);

        //确认累计效果 如 毒
        //SOUND FX
        PlayDamageSFX(character);

        //VFX 溅血效果
        PlayDamageVFX(character);

        //如果是 AI 将敌人设置为发动攻击的人
        if (character is AICharacterManager aiCharacter)
        {
            if (aiCharacter.CanTargetEnemy(characterCausingDamage))
            {
                aiCharacter.aiCharacterCombatManager.currentTarget = characterCausingDamage;
            }
        }
    }

    protected virtual void CalculteDamage(CharacterManager character)
    {
        if (!character.IsOwner)
            return;

        if (characterCausingDamage != null)
        {
            //确认对方是否有伤害修饰符
        }

        //属性减伤

        //装备减伤

        //将所有伤害加起来
        finalDamageDealt = Mathf.RoundToInt(physicalDamage + magicalDamage + fireDamage + lightningDamage + holyDamage);
        if (finalDamageDealt <= 0)
        {
            finalDamageDealt = 1;
        }

        //Debug.Log("Cause Damage");
        character.characterNetworkManager.currentHealth.Value -= finalDamageDealt;

        //计算削韧值
        character.characterStatsManager.totalPoiseDamage -= poiseDamage;
        character.characterCombatManager.previousPoiseDamageTaken = poiseDamage;
        //Debug.Log("Poise Damage Taken: " + poiseDamage + " Total Poise Damage: " + character.characterStatsManager.totalPoiseDamage);

        float remainingPoise = character.characterStatsManager.basePoiseDefense + character.characterStatsManager.offensivePoiseBonus + character.characterStatsManager.totalPoiseDamage;

        if (remainingPoise <= 0)
        {
            poiseIsBroken = true;
            character.characterStatsManager.totalPoiseDamage = 0;
        }

        character.characterStatsManager.poiseResetTimer = character.characterStatsManager.defaultPoiseResetTimer;
    }

    protected void CalculateStanceDamage(CharacterManager character)
    {
        AICharacterManager aiCharacter = character as AICharacterManager;

        //自定义削韧值
        float stanceDamage = poiseDamage;

        if (aiCharacter != null)
        {
            aiCharacter.aiCharacterCombatManager.DamageStance(stanceDamage);
        }

    }

    protected void PlayDamageVFX(CharacterManager character)
    {
        //火焰伤害特效
        //雷电伤害特效
        //等等

        character.characterEffectsManager.PlayBloodSplatterVFX(contactPoint);
    }

    protected void PlayDamageSFX(CharacterManager character)
    {
        AudioClip physicalSFX = WorldSoundFXManager.instance.ChooseRandomSFXFromArray(WorldSoundFXManager.instance.physicalDamageSFX);

        character.characterSoundFXManager.PlaySoundFX(physicalSFX);
        character.characterSoundFXManager.PlayDamageGruntSFX();
    }

    protected void PlayDirectionalBasedDamageAnimation(CharacterManager character)
    {
        if (!character.IsOwner)
            return;

        var animator = character.characterAnimatorManager;
        bool alwaysPlayPing = character is AIMaleniaCharacterManager;
        if (alwaysPlayPing)
            PlayPingDamageAnimation(animator);

        if (character.isDead.Value)
            return;

        // 喝药时被打，先取消喝药状态
        if (character is PlayerManager playerManager)
            playerManager.playerCombatManager.CancelUsingItem();

        // 如果 malenia 正在攻击，且 impactType 小于等于 LongStagger 或者玩家正在被反击，则不播放受击动画
        bool maleniaIsAttacking = character.characterCombatManager is AIMaleniaCharacterCombatManager malenia &&
            malenia.IsInAttackState;
        if (maleniaIsAttacking && (impactType <= (int)ImpactType.LongStagger ||
            character.characterNetworkManager.isBeingRiposted.Value))
            return;

        bool playerHitByBossWithFixedImpact = character is PlayerManager &&
            (characterCausingDamage is AIMaleniaCharacterManager or AIBOSS01CharacterManager ||
             characterCausingDamage?.characterCombatManager is AIBOSS02CharacterCombatManager { UseFixedImpact: true });
        if (poiseIsBroken || maleniaIsAttacking || playerHitByBossWithFixedImpact)
        {
            if (!maleniaIsAttacking &&
                (!character.characterCombatManager.CanPlayInterruptAnimation() ||
                 character.characterCombatManager is AIBossCharacterCombatManager { isPerformingAttackAction: true }))
                return;

            switch (impactType)
            {
                case (int)ImpactType.None:
                    if (!alwaysPlayPing)
                        PlayPingDamageAnimation(animator);
                    return;

                case (int)ImpactType.ShortStagger:
                    damageAnimation = ResolveDirectionalDamageAnimation(
                            animator.hit_Forward_Light_01,
                            animator.hit_Back_Light_01,
                            animator.hit_Left_Light_01,
                            animator.hit_Right_Light_01);
                    break;
                case (int)ImpactType.ModerateStagger:
                    damageAnimation = ResolveDirectionalDamageAnimation(
                            animator.hit_Forward_Medium_01,
                            animator.hit_Back_Medium_01,
                            animator.hit_Left_Medium_01,
                            animator.hit_Right_Medium_01);
                    break;
                case (int)ImpactType.LongStagger:
                    damageAnimation = ResolveDirectionalDamageAnimation(
                            animator.hit_Forward_Heavy_01,
                            animator.hit_Back_Heavy_01,
                            animator.hit_Left_Heavy_01,
                            animator.hit_Right_Heavy_01);
                    break;
                case (int)ImpactType.Knockdown:
                    damageAnimation = animator.hit_Knockdown_01;
                    break;
                case (int)ImpactType.LaunchUp:
                    if (character is AICharacterManager aiCharacter &&
                        !aiCharacter.aiCharacterCombatManager.CanBeLaunched)
                        goto case (int)ImpactType.LongStagger;

                    damageAnimation = animator.hit_launch_up_01;
                    break;
                default:
                    damageAnimation = ResolveDirectionalDamageAnimation(
                        animator.hit_Forward_Medium_01,
                        animator.hit_Back_Medium_01,
                        animator.hit_Left_Medium_01,
                        animator.hit_Right_Medium_01);
                    break;
            }
            if (!HasHitReactionState(character.animator, damageAnimation))
            {
                damageAnimation = ResolveDirectionalDamageAnimation(
                    animator.hit_Forward_Medium_01,
                    animator.hit_Back_Medium_01,
                    animator.hit_Left_Medium_01,
                    animator.hit_Right_Medium_01);

                if (!HasHitReactionState(character.animator, damageAnimation))
                {
                    if (!alwaysPlayPing)
                        PlayPingDamageAnimation(animator);
                    return;
                }
            }

            if (impactType == (int)ImpactType.LaunchUp && damageAnimation == animator.hit_launch_up_01 &&
                character is AICharacterManager launchedCharacter)
            {
                launchedCharacter.aiCharacterCombatManager.ResetStanceForLaunchReaction();
            }

            animator.PlayerTargetActionAnimation(damageAnimation, true);
            character.characterCombatManager.DestoryAllAttemptedActions();
            character.characterCombatManager.CloseAllDamageColliders();
        }
        else if (!alwaysPlayPing)
        {
            PlayPingDamageAnimation(animator);
        }
    }

    private static bool HasHitReactionState(Animator animator, string stateName)
    {
        if (string.IsNullOrEmpty(stateName))
            return false;

        const string layerName = "Action Override";
        int layer = animator.GetLayerIndex(layerName);
        if (layer < 0)
            return false;

        return animator.HasState(layer, Animator.StringToHash($"{layerName}.{stateName}")) ||
               animator.HasState(layer, Animator.StringToHash($"{layerName}.Guard and Hit Reactions.{stateName}"));
    }

    private void PlayPingDamageAnimation(CharacterAnimatorManager animator)
    {
        if (!animator.hasPingHitAnimation)
            return;

        string state = ResolveDirectionalDamageAnimation(
            animator.hit_Forward_Ping_01,
            animator.hit_Back_Ping_01,
            animator.hit_Left_Ping_01,
            animator.hit_Right_Ping_01);
        animator.PlayPingHit(state);
    }

    private string ResolveDirectionalDamageAnimation(string front, string back, string left, string right)
    {
        if (angleHitFrom <= -145f || angleHitFrom >= 145f)
            return front;
        if (angleHitFrom < -45f)
            return left;
        if (angleHitFrom > 45f)
            return right;
        return back;
    }
}
