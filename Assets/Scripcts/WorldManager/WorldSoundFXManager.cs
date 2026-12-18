using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class WorldSoundFXManager : MonoBehaviour
{
    public static WorldSoundFXManager instance;

    [Header("Background Music")]
    public AudioClip titleMusic;
    public AudioClip explorationMusic;
    [Range(0, 1)] public float titleVolume = 0.204f;
    [Range(0, 1)] public float explorationVolume = 0.386f;
    private bool inWorld;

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
    public AudioClip throwImpactSFX;
    public AudioClip deathSFX;

    [Header("Interaction Sounds")]
    public AudioClip doorOpenSFX;
    public AudioClip chestOpenSFX;

    public void PlayInteractionSFX(AudioClip clip, Vector3 position)
    {
        if (!clip) return;

        var emitter = new GameObject(clip.name);
        emitter.transform.position = position;
        var source = emitter.AddComponent<AudioSource>();
        source.outputAudioMixerGroup = interactionGroup;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 4f;
        source.maxDistance = 15f;
        source.PlayOneShot(clip, GetSFXVolume(clip));
        Destroy(emitter, clip.length + 0.2f);
    }

    [Header("Block SFX")]
    public AudioClip blockSFX;

    [Header("Audio Mixer Groups")]
    public AudioMixerGroup combatGroup;
    public AudioMixerGroup movementGroup;
    public AudioMixerGroup voiceGroup;
    public AudioMixerGroup magicGroup;
    public AudioMixerGroup interactionGroup;

    [System.Serializable]
    private struct ClipLevel
    {
        public AudioClip clip;
        [Range(-24f, 12f)] public float decibels;
    }

    [Header("Clip Balance (SFX and Boss Music)")]
    [SerializeField] private ClipLevel[] clipLevels = new ClipLevel[0];
    private readonly Dictionary<AudioClip, float> gainByClip = new Dictionary<AudioClip, float>();

    public static float GetSFXVolume(AudioClip clip, float volume = 1f)
    {
        if (instance && clip && instance.gainByClip.TryGetValue(clip, out float gain))
            return Mathf.Clamp(volume * gain, 0f, 4f);

        return volume;
    }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            foreach (var level in clipLevels)
            {
                if (level.clip)
                    gainByClip[level.clip] = Mathf.Pow(10f, level.decibels / 20f);
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (instance != this) return;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        inWorld = scene.name == "Scene_World_Scene_01";
        if (bossFade != null) StopCoroutine(bossFade);
        bossFade = null;
        playingBoss = null;
        bossIntroPlayer.Stop();
        bossLoopPlayer.Stop();
        if (inWorld || scene.name == "Scene_Manu")
            PlayBackgroundMusic();

        var ui = PlayerUIManager.instance;
        if (ui && ui.playerUIPopUpManager)
        {
            if (inWorld) ui.playerUIPopUpManager.ShowLocation();
            else ui.playerUIPopUpManager.HideLocation();
        }
    }

    private void PlayBackgroundMusic()
    {
        bossLoopPlayer.clip = inWorld ? explorationMusic : titleMusic;
        bossLoopPlayer.loop = true;
        bossLoopPlayer.volume = inWorld ? explorationVolume : titleVolume;
        if (bossLoopPlayer.clip) bossLoopPlayer.Play();
    }

    public void OnLocalPlayerDeath()
    {
        if (playingBoss) StopBossTrack(playingBoss);
    }

    public void PlayBossTrack(AIBossCharacterManager boss, AudioClip bossIntro, AudioClip bossLoop)
    {
        if (!bossLoop) return;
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
            bossIntroPlayer.volume = GetSFXVolume(bossIntro, .5f);
            bossIntroPlayer.clip = bossIntro;
            bossIntroPlayer.loop = false;
            bossIntroPlayer.Play();

            bossLoopPlayer.volume = GetSFXVolume(bossLoop, .5f);
            bossLoopPlayer.clip = bossLoop;
            bossLoopPlayer.loop = true;
            bossLoopPlayer.PlayDelayed(bossIntroPlayer.clip.length);
        }
        else
        {
            bossLoopPlayer.volume = GetSFXVolume(bossLoop, .5f);
            bossLoopPlayer.clip = bossLoop;
            bossLoopPlayer.loop = true;
            bossLoopPlayer.Play();
        }
    }

    public void StopBossTrack(AIBossCharacterManager boss)
    {
        if (!playingBoss || playingBoss != boss)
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
        if (inWorld) PlayBackgroundMusic();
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
