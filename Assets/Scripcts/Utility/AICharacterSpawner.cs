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

            spawnedAICharacter.GetComponent<NetworkObject>().Spawn();
            aiCharacrer = spawnedAICharacter.GetComponent<AICharacterManager>();
        }
    }

    public void ResetSpawnedCharacter()
    {
        if (spawnedAICharacter == null)
            return;

        if (aiCharacrer == null)
            return;

        if (aiCharacrer is AIBossCharacterManager boss && boss.hasBeenDefeated.Value)
            return;

        spawnedAICharacter.transform.position = transform.position;
        spawnedAICharacter.transform.rotation = transform.rotation;

        aiCharacrer.aiCharacterNetworkManager.currentHealth.Value = aiCharacrer.aiCharacterNetworkManager.maxHealth.Value;

        aiCharacrer.aiCharacterCombatManager.previousPoiseDamageTaken = 0f;

        aiCharacrer.currentState = aiCharacrer.idle;
        aiCharacrer.navMeshAgent.Warp(transform.position);

        aiCharacrer.aiCharacterNetworkManager.isMoving.Value = false;

        aiCharacrer.aiCharacterCombatManager.currentTarget = null;

        if (aiCharacrer.isDead.Value)
        {
            aiCharacrer.isDead.Value = false;
            aiCharacrer.characterAnimatorManager.PlayerTargetActionAnimation("Empty", false, false, true, true, true, true);
        }

        aiCharacrer.characterUIManager.ResetCharacterHPBar();
    }
}
