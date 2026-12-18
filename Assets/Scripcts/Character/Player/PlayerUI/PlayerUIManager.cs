using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine.EventSystems;

public class PlayerUIManager : MonoBehaviour
{
    public static PlayerUIManager instance;

    [HideInInspector] public PlayerUIHudManager playerUIHudManager;
    [HideInInspector] public PlayerUIPopUpManager playerUIPopUpManager;
    [HideInInspector] public PlayerUICharacterMenuManager playerUICharacterMenuManager;
    [HideInInspector] public PlayerUIEquipmentManager playerUIEquipmentManager;
    [HideInInspector] public PlayerUISiteOfGraceManager playerUISiteOfGraceManager;
    [HideInInspector] public PlayerUILoadingScreenManager playerUILoadingScreenManager;
    [HideInInspector] public PlayerUISpellManager playerUISpellManager;
    [HideInInspector] public PlayerUIInventoryMenuManager playerUIInventoryMenuManager;

    [Header("UI Flags")]
    public bool menuWindowIsOpen = false;
    public bool popUpWindowIsOpen = false;

    [Header("UI Sound FX")]
    public AudioSource uiAudioSource;
    public AudioClip mainMenuOpenSFX;
    public AudioClip menuOpenSFX;
    public AudioClip menuCloseSFX;
    public AudioClip navigateSFX;
    public AudioClip confirmSFX;
    public AudioClip cancelSFX;
    public AudioClip errorSFX;

    public AudioClip equipSFX;
    public AudioClip unequipSFX;

    public AudioClip ruinChangedSFX;
    public AudioClip runeGainSFX;
    public AudioClip exchangeAshOfWarSFX;

    private GameObject lastSelectedObject;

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

        playerUIHudManager = GetComponentInChildren<PlayerUIHudManager>();
        playerUIPopUpManager = GetComponentInChildren<PlayerUIPopUpManager>();
        playerUICharacterMenuManager = GetComponentInChildren<PlayerUICharacterMenuManager>();
        playerUIEquipmentManager = GetComponentInChildren<PlayerUIEquipmentManager>();
        playerUISiteOfGraceManager = GetComponentInChildren<PlayerUISiteOfGraceManager>();
        playerUILoadingScreenManager = GetComponentInChildren<PlayerUILoadingScreenManager>();
        playerUISpellManager = GetComponentInChildren<PlayerUISpellManager>();
        playerUIInventoryMenuManager = GetComponentInChildren<PlayerUIInventoryMenuManager>();
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    public void CloseAllWindows()
    {
        if (menuWindowIsOpen)
        {
            playerUICharacterMenuManager.CloseCharacterMenu();
            playerUIEquipmentManager.CloseEquipmentMenu();
            playerUISiteOfGraceManager.CloseMainMenu();
        }
    }

    public void PlayUISoundFX(AudioClip clip)
    {
        if (clip == null || uiAudioSource == null)
            return;

        uiAudioSource.PlayOneShot(clip, WorldSoundFXManager.GetSFXVolume(clip));
    }

    private int lastMenuCloseFrame = -1;

    public void PlayMenuCloseSoundFX()
    {
        // CloseAllWindows can close multiple panels in one frame.
        if (lastMenuCloseFrame == Time.frameCount)
            return;

        lastMenuCloseFrame = Time.frameCount;
        lastSelectedObject = null;
        PlayUISoundFX(menuCloseSFX);
    }
    public void PlayMenuOpenSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(menuOpenSFX);
    }
    public void PlayMainMenuOpenSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(mainMenuOpenSFX);
    }
    public void PlayConfirmSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(confirmSFX);
    }
    public void PlayCancelSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(cancelSFX);
    }
    public void PlayErrorSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(errorSFX);
    }

    public void PlayEquipSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(equipSFX);
    }

    public void PlayUnequipSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(unequipSFX);
    }

    public void PlayRuinChangedSoundFX()
    {
        PlayUISoundFX(ruinChangedSFX);
    }

    public void PlayExchangeAshOfWarSoundFX()
    {
        lastSelectedObject = null;
        PlayUISoundFX(exchangeAshOfWarSFX);
    }

    void LateUpdate()
    {
        if ((!menuWindowIsOpen && TitleScreenManager.instance == null) || EventSystem.current == null)
        {
            lastSelectedObject = null;
            return;
        }

        var currentSelectedObject = EventSystem.current.currentSelectedGameObject;
        if (currentSelectedObject != lastSelectedObject)
        {
            if (lastSelectedObject != null && currentSelectedObject != null)
                PlayUISoundFX(navigateSFX);

            lastSelectedObject = currentSelectedObject;
        }

    }

}
