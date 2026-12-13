using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class AICharacterSpawner : MonoBehaviour
{
    private AICharacterManager aiCharacrer;

    [Header("Spawner Settings")]
    [SerializeField] private GameObject aiCharacterPrefab;
    [SerializeField] private GameObject spawnedAICharacter;

    [Header("Regular Enemy Loot")]
    [SerializeField] private bool overrideLoot;
    [Tooltip("Each entry rolls independently per nearby player. An empty override disables drops.")]
    [SerializeField] private List<AICharacterInventoryManager.LootEntry> loot = new List<AICharacterInventoryManager.LootEntry>();

    void Start()
    {
        WorldAIManager.instance.SpawnCharacter(this);
        gameObject.SetActive(false);
    }

    public void AttemptToSpawnAICharacter()
    {
        if (NetworkManager.Singleton && NetworkManager.Singleton.IsServer && !spawnedAICharacter)
        {
            spawnedAICharacter = Instantiate(aiCharacterPrefab, transform.position, transform.rotation);

            aiCharacrer = spawnedAICharacter.GetComponent<AICharacterManager>();
            if (overrideLoot && !(aiCharacrer is AIBossCharacterManager) &&
                spawnedAICharacter.TryGetComponent(out AICharacterInventoryManager inventory))
                inventory.SetLootOverride(loot);

            spawnedAICharacter.GetComponent<NetworkObject>().Spawn();
        }
    }

    public void ResetSpawnedCharacter()
    {
        if (aiCharacrer == null || !aiCharacrer.IsSpawned || !aiCharacrer.IsOwner)
            return;

        var boss = aiCharacrer as AIBossCharacterManager;
        if (boss != null && boss.hasBeenDefeated.Value)
            return;

        aiCharacrer.attack.ResetAttackForRespawn(aiCharacrer);
        aiCharacrer.aiCharacterCombatManager.ResetCombatForRespawn();

        var agent = aiCharacrer.navMeshAgent;
        if (agent != null && agent.isActiveAndEnabled && agent.Warp(transform.position) && agent.isOnNavMesh)
            agent.ResetPath();

        aiCharacrer.transform.SetPositionAndRotation(transform.position, transform.rotation);
        var network = aiCharacrer.aiCharacterNetworkManager;
        network.currentHealth.Value = network.maxHealth.Value;
        network.isMoving.Value = false;
        aiCharacrer.isDead.Value = false;

        if (boss != null)
            boss.ResetEncounter();
        else
            aiCharacrer.currentState = aiCharacrer.idle;

        if (boss == null || boss.hasBeenAwakened.Value)
            aiCharacrer.characterAnimatorManager.PlayerTargetActionAnimationInstantly("Empty", false, false, true, true, true, true);

        aiCharacrer.characterUIManager.ResetCharacterHPBar();
    }
}
