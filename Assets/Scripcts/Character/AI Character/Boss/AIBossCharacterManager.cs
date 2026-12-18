using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class AIBossCharacterManager : AICharacterManager
{
    //分配唯一的ID
    [Header("Boss ID")]
    public string bossID = "Boss_001";


    [Header("Boss Site Of Grace")]
    [SerializeField] private SiteOfGraceInteractable gracePrefab;
    [SerializeField] private int graceID = -1;
    [SerializeField] private Vector3 graceOffset;
    private Vector3 gracePosition;

    [Header("Boss Music")]
    [SerializeField] private AudioClip bossIntroMusic;
    [SerializeField] private AudioClip bossLoopMusic;
    private GameObject bossHPBar;

    [SerializeField] private List<FogWallInteractable> fogWalls;

    [Space(10)]
    [Header("Boss Status")]
    public NetworkVariable<bool> bossFightIsActive = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> hasBeenAwakened = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> hasBeenDefeated = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [SerializeField] private string sleepAnimation = "Sleep_01";
    [SerializeField] private string awakenAnimation = "Awaken_01";

    [Header("Phase Shift")]
    public float phaseShiftHealthThresholdPercent = 50f;
    [SerializeField] private string phaseChangeAnimation = "PhaseChange_01";
    [SerializeField] private CombatStanceState phaseTwoCombatStance;
    private bool hasPhaseChanged = false;
    private CombatStanceState phaseOneCombatStance;
    private CombatStanceState phaseTwoRuntimeStance;

    [Header("State")]
    [SerializeField] private BossSleepState bossSleepState;

    //[Header("Test")]
    //[SerializeField] private bool testDefeated = false;
    //当Boss生成，检查Save File（A List）
    //如果没有这个ID，就分配一个新的ID
    //如果有这个ID，检查,是否被唤醒，是否被击败过
    //如果被击败过，就disable掉这个Boss的生成
    //如果没有被击败过，就保持active状态


    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        bossFightIsActive.OnValueChanged += OnBossFightIsActiveChanged;
        OnBossFightIsActiveChanged(false, bossFightIsActive.Value);

        if (IsServer)
        {
            var data = WorldSaveGameManager.instance.currentCharacterData;
            hasBeenDefeated.Value = data.bossesDefeated.TryGetValue(bossID, out bool defeated) && defeated;
            hasBeenAwakened.Value = data.bossesAwakened.TryGetValue(bossID, out bool awakened) && awakened;

            data.bossesAwakened[bossID] = hasBeenAwakened.Value;
            data.bossesDefeated[bossID] = hasBeenDefeated.Value;
            gracePosition = transform.TransformPoint(graceOffset);
            if (hasBeenDefeated.Value)
            {
                SpawnBossGrace();
                aiCharacterNetworkManager.isActive.Value = false;
                return;
            }

            StartCoroutine(ApplyFogWallState());
        }

        if (IsOwner)
        {
            bossSleepState = Instantiate(bossSleepState);
            phaseOneCombatStance = combatStance;

            currentState = bossSleepState;
        }

        if (!isDead.Value && !hasBeenAwakened.Value)
        {
            animator.Play(sleepAnimation);
        }
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        bossFightIsActive.OnValueChanged -= OnBossFightIsActiveChanged;
        if (WorldSoundFXManager.instance != null)
            WorldSoundFXManager.instance.StopBossTrack(this);
        Destroy(bossHPBar);
    }

    public void ResetEncounter()
    {
        currentState = bossSleepState;
        hasPhaseChanged = false;
        combatStance = phaseOneCombatStance;

        if (phaseTwoRuntimeStance != null)
        {
            Destroy(phaseTwoRuntimeStance);
            phaseTwoRuntimeStance = null;
        }

        bossFightIsActive.Value = false;
    }

    public void OnBossFightIsActiveChanged(bool oldValue, bool newValue)
    {
        if (newValue && !hasBeenDefeated.Value)
        {
            WorldSoundFXManager.instance.PlayBossTrack(this, bossIntroMusic, bossLoopMusic);

            Destroy(bossHPBar);
            var hud = PlayerUIManager.instance.playerUIHudManager;
            bossHPBar = Instantiate(hud.bossHPBarObject, hud.bossHPBarParent);
            bossHPBar.GetComponentInChildren<UI_Boss_HP_Bar>().EnableBossHPBar(this);
        }
        else if (oldValue)
        {
            WorldSoundFXManager.instance.StopBossTrack(this);

            if (characterNetworkManager.currentHealth.Value > 0)
                Destroy(bossHPBar);
        }
    }

    private IEnumerator GetFogWallsFromWorldObjectManager()
    {
        fogWalls = new List<FogWallInteractable>();

        while (fogWalls.Count == 0)
        {
            foreach (var fogWall in WorldObjectManager.instance.fogWalls)
            {
                if (fogWall.bossID == bossID)
                {
                    fogWalls.Add(fogWall);
                }
            }

            if (fogWalls.Count == 0)
                yield return new WaitForEndOfFrame();
        }
    }

    public override IEnumerator ProcessDeathEvent(bool manuallySelectedDeathAnimation = false)
    {
        ScheduleGoldRewards();
        PlayerUIManager.instance.playerUIPopUpManager.SendBossDefeatedPopUp("GREAT FOE FELLED");

        if (IsOwner)
        {
            characterNetworkManager.currentHealth.Value = 0;
            isDead.Value = true;
            bossFightIsActive.Value = false;

            foreach (var fogWall in fogWalls)
            {
                fogWall.isActive.Value = false;
            }

            //重置所有FLAG

            //如果在空中，选择播放其他动画

            if (!manuallySelectedDeathAnimation && !characterNetworkManager.isBeingRiposted.Value)
            {
                characterAnimatorManager.PlayerTargetActionAnimation("Death_01", true);
            }

            hasBeenAwakened.Value = true;
            hasBeenDefeated.Value = true;

            currentState = bossSleepState;

            var save = WorldSaveGameManager.instance;
            save.currentCharacterData.bossesDefeated[bossID] = true;
            save.currentCharacterData.bossesAwakened[bossID] = true;
            SpawnBossGrace();
            save.SaveHostGame();
        }

        yield return new WaitForSeconds(5);

        //虚化

        //消失
    }

    private void SpawnBossGrace()
    {
        if (!IsServer || !gracePrefab || graceID < 0)
            return;

        if (WorldObjectManager.instance.siteOfGraces.Exists(site => site && site.siteOfGraceID == graceID))
            return;

        var grace = Instantiate(gracePrefab, gracePosition, Quaternion.identity);
        grace.siteOfGraceID = graceID;
        grace.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
    }

    public void AwakenBoss()
    {
        if (IsOwner && !bossFightIsActive.Value && !hasBeenDefeated.Value && !isDead.Value)
        {
            if (!hasBeenAwakened.Value)
            {
                characterAnimatorManager.PlayerTargetActionAnimation(awakenAnimation, true);
            }

            bossFightIsActive.Value = true;
            hasBeenAwakened.Value = true;
            currentState = idle;

            if (!WorldSaveGameManager.instance.currentCharacterData.bossesAwakened.ContainsKey(bossID))
            {
                //如果没有这个ID，就分配一个新的ID
                WorldSaveGameManager.instance.currentCharacterData.bossesAwakened.Add(bossID, true);
                WorldSaveGameManager.instance.currentCharacterData.bossesDefeated.Add(bossID, false);
            }
            else
            {
                WorldSaveGameManager.instance.currentCharacterData.bossesAwakened.Remove(bossID);
                WorldSaveGameManager.instance.currentCharacterData.bossesDefeated.Remove(bossID);

                WorldSaveGameManager.instance.currentCharacterData.bossesAwakened.Add(bossID, true);
                WorldSaveGameManager.instance.currentCharacterData.bossesDefeated.Add(bossID, false);
            }

            foreach (var fogWall in fogWalls)
            {
                fogWall.isActive.Value = true;
            }

            WorldSaveGameManager.instance.SaveBossInfo(bossID, hasBeenAwakened.Value, hasBeenDefeated.Value);
        }
    }

    public void PhaseChange()
    {
        //切换阶段
        if (!phaseTwoCombatStance || hasPhaseChanged)
            return;

        hasPhaseChanged = true;

        Debug.Log("Phase Change Triggered");

        characterAnimatorManager.PlayerTargetActionAnimation(phaseChangeAnimation, true);

        phaseTwoRuntimeStance = Instantiate(phaseTwoCombatStance);
        combatStance = phaseTwoRuntimeStance;
        currentState = combatStance;
    }

    private IEnumerator ApplyFogWallState()
    {
        yield return GetFogWallsFromWorldObjectManager(); // 先等列表填满（雾门已 spawn）

        foreach (var fogWall in fogWalls)
        {
            fogWall.isActive.Value = hasBeenAwakened.Value && !hasBeenDefeated.Value;
        }

        if (hasBeenDefeated.Value)
        {
            aiCharacterNetworkManager.isActive.Value = false;
        }
    }

}
