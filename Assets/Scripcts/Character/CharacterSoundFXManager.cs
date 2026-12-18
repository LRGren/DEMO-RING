using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

public class CharacterSoundFXManager : MonoBehaviour
{
    [Header("Damage Grunt SFX")]
    public AudioClip[] damageGrunts;

    [Header("Attack Grunt SFX")]
    public AudioClip[] attackGrunts;

    [Header("Footstep SFX")]
    public AudioClip[] footstepSFX;
    public AudioClip[] footstepSFXGrass;
    public AudioClip[] footstepSFXDirt;
    public AudioClip[] footstepSFXStone;

    [Header("Pick Up Item SFX")]
    public AudioClip pickUpItemSFX;

    [Header("Stance Break SFX")]
    public AudioClip stanceBreakSFX;

    [Header("Restore Site Of Grace SFX")]
    public AudioClip restoreSiteOfGraceSFX;

    [Header("Flasks SFX")]
    public AudioClip flaskDrinkSFX;

    [Space(10)]

    [Header("Audio Sources")]
    public AudioSource combatAudioSource;
    private AudioSource criticalAudioSource;
    public AudioSource movementAudioSource;
    public AudioSource voiceAudioSource;
    public AudioSource magicAudioSource;
    public AudioSource interactionAudioSource;

    protected virtual void Awake()
    {
        combatAudioSource = GetComponent<AudioSource>();
    }

    protected virtual void Start()
    {
        WorldSoundFXManager soundManager = WorldSoundFXManager.instance;

        combatAudioSource.outputAudioMixerGroup = soundManager.combatGroup;

        // 创建其他音频源并设置它们的输出混音组
        movementAudioSource = CreateAudioSource(soundManager.movementGroup);
        voiceAudioSource = CreateAudioSource(soundManager.voiceGroup);
        magicAudioSource = CreateAudioSource(soundManager.magicGroup);
        interactionAudioSource = CreateAudioSource(soundManager.interactionGroup);

    }

    private AudioSource CreateAudioSource(AudioMixerGroup mixerGroup)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();

        source.outputAudioMixerGroup = mixerGroup;

        // 配置播放器参数
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 1.0f; // 3D 音效
        source.dopplerLevel = 0.0f; // 禁用多普勒效应
        source.minDistance = 2.0f;
        source.maxDistance = 25.0f;
        source.rolloffMode = AudioRolloffMode.Logarithmic; // 对数衰减

        return source;
    }

    public void PlaySoundFX(AudioClip soundFX, float volume = 1f, bool randomizePitch = true, float randomPitchRange = 0.1f, AudioSource source = null)
    {
        if (soundFX == null)
            return;

        if (source == null)
            source = combatAudioSource;

        if (source == null)
            return;

        source.pitch = 1f;

        if (randomizePitch)
        {
            source.pitch += UnityEngine.Random.Range(-randomPitchRange, randomPitchRange);
        }

        source.PlayOneShot(soundFX, WorldSoundFXManager.GetSFXVolume(soundFX, volume));
    }

    public virtual void PlayJumpSFX()
    {
        PlaySoundFX(WorldSoundFXManager.instance.jumpSFX, 0.32f, randomPitchRange: 0.04f, source: movementAudioSource);
    }

    public virtual void PlayLandSFX(bool heavy)
    {
        var sounds = WorldSoundFXManager.instance;
        PlaySoundFX(heavy ? sounds.heavyLandSFX : sounds.landSFX, heavy ? 0.52f : 0.38f,
            randomPitchRange: 0.04f, source: movementAudioSource);
    }

    public void PlayRollSFX()
    {
        PlaySoundFX(WorldSoundFXManager.instance.rollSFX, source: movementAudioSource);
    }

    public bool DeathAnimationStarted { get; private set; }

    public void PlayDeathSFX(AnimationEvent evt)
    {
        // A restored corpse starts on the last frame, not at the moment of death.
        if (DeathAnimationStarted || (evt.isFiredByAnimator && evt.animatorStateInfo.normalizedTime >= 1f))
            return;

        DeathAnimationStarted = true;
        if (WorldSoundFXManager.instance)
        {
            PlaySoundFX(WorldSoundFXManager.instance.deathSFX, 0.8f, false);
        }
    }

    public void ResetDeathSFX() => DeathAnimationStarted = false;

    public virtual void PlayDamageGruntSFX()
    {
        if (damageGrunts.Length == 0)
            return;

        AudioClip gruntClip = WorldSoundFXManager.instance.ChooseRandomSFXFromArray(damageGrunts);
        PlaySoundFX(gruntClip, source: voiceAudioSource);
    }

    public virtual void PlayAttackGruntSFX()
    {
        if (attackGrunts.Length == 0)
            return;

        AudioClip gruntClip = WorldSoundFXManager.instance.ChooseRandomSFXFromArray(attackGrunts);
        PlaySoundFX(gruntClip, source: voiceAudioSource);
    }

    public virtual void PlayFootstepSFX(GameObject surfaceObject, CharacterManager character)
    {
        AudioClip footstepClip = WorldSoundFXManager.instance.ChooseRandomFootstepSFXBasedOnSurfaceType(surfaceObject, character);

        PlaySoundFX(footstepClip, 0.2f, source: movementAudioSource);
    }

    public virtual void PlayStanceBreakSFX()
    {
        PlaySoundFX(WorldSoundFXManager.instance.stanceBreakSFX, source: combatAudioSource);
    }

    // Animation event on the attacker. Each clip includes both the strike and withdrawal.
    public void PlayCriticalStrikeSFX(AudioClip timingVariant)
    {
        var clip = timingVariant != null ? timingVariant : WorldSoundFXManager.instance.criticalStrikeSFX;
        if (!criticalAudioSource)
        {
            criticalAudioSource = CreateAudioSource(combatAudioSource.outputAudioMixerGroup);
            criticalAudioSource.minDistance = 4f;
        }
        PlaySoundFX(clip, randomizePitch: false, source: criticalAudioSource);
    }

    public virtual void PlayBlockSFX()
    {
        PlaySoundFX(WorldSoundFXManager.instance.blockSFX, source: combatAudioSource);
    }

}
