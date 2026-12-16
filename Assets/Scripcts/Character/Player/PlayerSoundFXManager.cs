using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSoundFXManager : CharacterSoundFXManager
{
    PlayerManager player;

    protected override void Awake()
    {
        base.Awake();
        player = GetComponent<PlayerManager>();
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
