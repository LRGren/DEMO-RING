using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSoundFXManager : CharacterSoundFXManager
{
    PlayerManager player;

    [Header("Footstep Layers")]
    [SerializeField] private AudioClip[] unarmoredStepSFX;
    [SerializeField, Range(0f, 1f)] private float unarmoredStepVolume = 0.085f;
    [SerializeField] private AudioClip[] armoredStepSFX;
    [SerializeField, Range(0f, 1f)] private float armoredStepVolume = 0.23f;

    private float nextFootstepTime;

    protected override void Awake()
    {
        base.Awake();
        player = GetComponent<PlayerManager>();
    }

    public override void PlayFootstepSFX(GameObject surfaceObject, CharacterManager character)
    {
        if (!movementAudioSource || !surfaceObject || !character || Time.time < nextFootstepTime)
            return;

        base.PlayFootstepSFX(surfaceObject, character);
        PlayEquipmentMovementSFX(1f);
    }

    public override void PlayJumpSFX()
    {
        if (!movementAudioSource || !WorldSoundFXManager.instance)
            return;

        nextFootstepTime = Time.time + 0.12f;
        base.PlayJumpSFX();
        PlayEquipmentMovementSFX(1.1f);
    }

    public override void PlayLandSFX(bool heavy)
    {
        if (!movementAudioSource || !WorldSoundFXManager.instance)
            return;

        nextFootstepTime = Time.time + 0.14f;
        base.PlayLandSFX(heavy);
        PlayEquipmentMovementSFX(heavy ? 1.6f : 1.3f);
    }

    private void PlayEquipmentMovementSFX(float volumeMultiplier)
    {

        bool armored = player.playerNetworkManager.legEquipmentID.Value != -1;
        var clips = armored ? armoredStepSFX : unarmoredStepSFX;
        var clip = WorldSoundFXManager.instance.ChooseRandomSFXFromArray(clips);

        // Share the ground sound's pitch without changing it again for this step.
        if (clip)
            movementAudioSource.PlayOneShot(clip, WorldSoundFXManager.GetSFXVolume(clip,
                (armored ? armoredStepVolume : unarmoredStepVolume) * volumeMultiplier));
    }

    public override void PlayBlockSFX()
    {
        var weapon = player.playerNetworkManager.GetBlockingWeapon();
        var clips = weapon?.blocks;
        if (clips == null || clips.Length == 0)
            return;

        var clip = WorldSoundFXManager.instance.ChooseRandomSFXFromArray(clips);
        if (clip != null)
            PlaySoundFX(clip);
    }
}
