using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class WorldSoundFXManager : MonoBehaviour
{
    public static WorldSoundFXManager instance;

    [Header("Boss Track")]
    public AudioSource bossIntroPlayer;
    public AudioSource bossLoopPlayer;
    private AIBossCharacterManager playingBoss;
    private Coroutine bossFade;

    [Header("Damage Sounds")]
    public AudioClip[] physicalDamageSFX;

    [Header("Action Sounds")]
    public AudioClip[] weaponSwitchSFX;
    public AudioClip jumpSFX;
    public AudioClip landSFX;
    public AudioClip heavyLandSFX;
    public AudioClip rollSFX;
    public AudioClip[] releaseArrowSFX;
    public AudioClip[] notchArrowSFX;
    public AudioClip flaskDrinkSFX;

    [Header("Stance Break SFX")]
    public AudioClip stanceBreakSFX;

    [Header("Critical Strike SFX")]
    public AudioClip criticalStrikeSFX;

    [Header("Block SFX")]
    public AudioClip blockSFX;

    [Header("Audio Mixer Groups")]
    public AudioMixerGroup combatGroup;
    public AudioMixerGroup movementGroup;
    public AudioMixerGroup voiceGroup;
    public AudioMixerGroup magicGroup;
    public AudioMixerGroup interactionGroup;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    public void PlayBossTrack(AIBossCharacterManager boss, AudioClip bossIntro, AudioClip bossLoop)
    {
        playingBoss = boss;
        if (bossFade != null)
        {
            StopCoroutine(bossFade);
            bossFade = null;
        }

        bossIntroPlayer.Stop();
        bossLoopPlayer.Stop();
        if (bossIntro != null)
        {
            bossIntroPlayer.volume = .5f;
            bossIntroPlayer.clip = bossIntro;
            bossIntroPlayer.loop = false;
            bossIntroPlayer.Play();

            bossLoopPlayer.volume = .5f;
            bossLoopPlayer.clip = bossLoop;
            bossLoopPlayer.loop = true;
            bossLoopPlayer.PlayDelayed(bossIntroPlayer.clip.length);
        }
        else
        {
            bossLoopPlayer.volume = .5f;
            bossLoopPlayer.clip = bossLoop;
            bossLoopPlayer.loop = true;
            bossLoopPlayer.Play();
        }
    }

    public void StopBossTrack(AIBossCharacterManager boss)
    {
        if (playingBoss != boss)
            return;

        playingBoss = null;
        bossFade = StartCoroutine(FadeOutAudioSourceOverTime());
    }

    private IEnumerator FadeOutAudioSourceOverTime()
    {
        while (bossLoopPlayer.volume > 0f || bossIntroPlayer.volume > 0f)
        {
            bossLoopPlayer.volume = Mathf.MoveTowards(bossLoopPlayer.volume, 0f, Time.unscaledDeltaTime);
            bossIntroPlayer.volume = Mathf.MoveTowards(bossIntroPlayer.volume, 0f, Time.unscaledDeltaTime);
            yield return null;
        }

        bossLoopPlayer.Stop();
        bossIntroPlayer.Stop();
        bossFade = null;
    }

    public AudioClip ChooseRandomSFXFromArray(AudioClip[] array)
    {
        if (array == null || array.Length == 0)
            return null;

        int idx = Random.Range(0, array.Length);
        return array[idx];
    }

    public AudioClip ChooseRandomFootstepSFXBasedOnSurfaceType(GameObject surfaceObject, CharacterManager character)
    {
        if (surfaceObject == null || character == null)
            return null;

        string surfaceTag = surfaceObject.tag;

        switch (surfaceTag)
        {
            case "Grass":
                return ChooseRandomSFXFromArray(character.characterSoundFXManager.footstepSFXGrass);
            case "Dirt":
                return ChooseRandomSFXFromArray(character.characterSoundFXManager.footstepSFXDirt);
            case "Stone":
                return ChooseRandomSFXFromArray(character.characterSoundFXManager.footstepSFXStone);
            default:
                return ChooseRandomSFXFromArray(character.characterSoundFXManager.footstepSFX);
        }
    }

}
