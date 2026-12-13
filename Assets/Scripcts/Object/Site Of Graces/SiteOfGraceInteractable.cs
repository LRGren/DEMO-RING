using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class SiteOfGraceInteractable : Interactable
{
    [Header("Site Of Grace Info")]
    public int siteOfGraceID;
    private readonly NetworkVariable<int> networkGraceID = new(-1);
    public NetworkVariable<bool> isActivated = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Particle Effects")]
    [SerializeField] private GameObject activatedParticleEffect;


    [Header("Site Of Grace Text")]
    [SerializeField] private string unactivatedSiteOfGraceText = "Press Y To Restore The Site Of Grace";
    [SerializeField] private string activatedSiteOfGraceText = "Press Y To Rest At The Site Of Grace";

    [Header("Teleport Position")]
    public Transform teleportPosition;

    protected override void Start()
    {
        base.Start();

        if (IsOwner)
        {
            if (WorldSaveGameManager.instance.currentCharacterData.siteOfGraceActivated.ContainsKey(siteOfGraceID))
            {
                isActivated.Value = WorldSaveGameManager.instance.currentCharacterData.siteOfGraceActivated[siteOfGraceID];
            }
            else
            {
                isActivated.Value = false;
            }
        }

        if (isActivated.Value)
        {
            activatedParticleEffect.SetActive(true);
            InteractableText = activatedSiteOfGraceText;
        }
        else
        {
            activatedParticleEffect.SetActive(false);
            InteractableText = unactivatedSiteOfGraceText;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
            networkGraceID.Value = siteOfGraceID;
        else
        {
            siteOfGraceID = networkGraceID.Value;
            OnIsActivatedChanged(false, isActivated.Value);
        }

        if (siteOfGraceID is >= 2 and <= 4)
            hostOnlyInteractable = true;

        isActivated.OnValueChanged += OnIsActivatedChanged;
        WorldObjectManager.instance.AddSiteOfGraceToList(this);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        isActivated.OnValueChanged -= OnIsActivatedChanged;
        WorldObjectManager.instance.RemoveSiteOfGraceFromList(this);
    }

    private void OnIsActivatedChanged(bool previousValue, bool newValue)
    {
        if (isActivated.Value)
        {
            activatedParticleEffect.SetActive(true);
            InteractableText = activatedSiteOfGraceText;
        }
        else
        {
            activatedParticleEffect.SetActive(false);
            InteractableText = unactivatedSiteOfGraceText;
        }
    }

    public void RestoreSiteOfGrace(PlayerManager player)
    {
        //Add the site of grace to the player's activated list
        isActivated.Value = true;
        if (WorldSaveGameManager.instance.currentCharacterData.siteOfGraceActivated.ContainsKey(siteOfGraceID))
            WorldSaveGameManager.instance.currentCharacterData.siteOfGraceActivated.Remove(siteOfGraceID);

        WorldSaveGameManager.instance.currentCharacterData.siteOfGraceActivated.Add(siteOfGraceID, true);

        if (IsServer)
            WorldSaveGameManager.instance.SaveHostGame();

        //Player An Animation
        player.playerAnimatorManager.PlayerTargetActionAnimation("Activate_Site_Of_Grace_01", true);

        player.characterSoundFXManager.PlaySoundFX(player.characterSoundFXManager.restoreSiteOfGraceSFX);

        //Sends A Pop Up To The Player Saying "Site Of Grace Restored"
        PlayerUIManager.instance.playerUIPopUpManager.SendSiteOfGraceActivatedPopUp("Site Of Grace Restored");

        StartCoroutine(WaitForAnimationToFinish(player));
    }

    public void RestAtSiteOfGrace(PlayerManager player)
    {
        player.playerNetworkManager.HideWeaponsServerRpc();
        player.playerAnimatorManager.PlayerTargetActionAnimation("Rest_Site_Of_Grace_01", true);

        //Debug.Log("Player is resting at the Site of Grace");
        //Play The Rest Animation
        //Update/Force Move Quest Character
        //Reset The Monsters In The Area

        //Reset The Player's Health And Stamina
        player.playerNetworkManager.currentHealth.Value = player.playerNetworkManager.maxHealth.Value;
        player.playerNetworkManager.currentStamina.Value = player.playerNetworkManager.maxStamina.Value;
        player.playerNetworkManager.currentFocusPoints.Value = player.playerNetworkManager.maxFocus.Value;

        player.playerNetworkManager.remainingHealthFlasks.Value = player.playerNetworkManager.maxHealthFlasks.Value;
        player.playerNetworkManager.remainingManaFlasks.Value = player.playerNetworkManager.maxManaFlasks.Value;

        var LocalCharacterDropItems = FindObjectsByType<LocalCharacterDropItem>(FindObjectsSortMode.None);
        foreach (var dropItem in LocalCharacterDropItems)
            Destroy(dropItem.gameObject);

        WorldSaveGameManager.instance.SaveHostGame();

        interactableCollider.enabled = true;

        var loadingScreen = PlayerUIManager.instance.playerUILoadingScreenManager;
        loadingScreen.ActivateLoadingScreen();

        // TODO: 当这个站点被激活时，重置所有怪物和敌人，但是如果当人物太多的时候，可能会导致性能问题，所以需要优化
        if (IsServer)
        {
            foreach (var boss in WorldAIManager.instance.spawnedInBossCharacters)
                if (boss && boss.IsSpawned && boss.hasBeenDefeated.Value)
                    boss.aiCharacterNetworkManager.isActive.Value = false;
        }

        WorldAIManager.instance.ResetAllCharacters();

        PlayerUIManager.instance.playerUIHudManager.RefreshHUDFromPlayer(player);

        PlayerUIManager.instance.playerUISiteOfGraceManager.UpdateCurrentSiteOfGraceID(siteOfGraceID);
        PlayerUIManager.instance.playerUISiteOfGraceManager.OpenMainMenu();

        loadingScreen.DeactivateLoadingScreen();
    }

    public void StandUpFromResting(PlayerManager player)
    {
        player.playerAnimatorManager.UpdateAnimatorTriggerParameters("StandUpAtSiteOfGrace");
        player.playerEquipmentManager.UnhideWeaponModels();
    }

    private IEnumerator WaitForAnimationToFinish(PlayerManager player)
    {
        Animator animator = player.animator;

        // 等 CrossFade 切到目标状态（跳过 0.2s 过渡）
        yield return null;

        while (true)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            // normalizedTime >= 1 表示播完（若循环则用 % 1 判断）
            if (state.normalizedTime >= 1f && !animator.IsInTransition(0))
                break;
            yield return null;
        }

        // 动画结束后执行后续逻辑
        interactableCollider.enabled = true;
    }

    public override void Interact(PlayerManager player)
    {
        base.Interact(player);

        if (isActivated.Value)
        {
            RestAtSiteOfGrace(player);
        }
        else
        {
            RestoreSiteOfGrace(player);
        }
    }

}
