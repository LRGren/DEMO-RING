using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Netcode;
using System.Linq;

public class WorldAIManager : MonoBehaviour
{
    public static WorldAIManager instance;

    [Header("Enemy Fill Light")]
    [SerializeField] private bool enableEnemyFill = true;
    [SerializeField, Range(0f, 1f)] private float enemyFillIntensity = 0.25f;
    [SerializeField] private Color enemyFillColor = new Color(214f / 255f, 226f / 255f, 1f);
    [SerializeField] private Vector3 enemyFillRotation = new Vector3(45f, -30f, 0f);

    private const uint EnemyFillLayer = 1u << 2;
    private Light enemyFill;

    [Header("Spawning")]
    public bool isPerformingLoadingScreenSpawn = false;
    private Coroutine spawnCoroutine;
    private Coroutine despawnCoroutine;
    private Coroutine resetCoroutine;

    [Header("Characters")]
    [SerializeField] private List<AICharacterSpawner> aiCharacterSpawners;
    public List<AICharacterManager> spawnedInCharacters;
    public List<AIBossCharacterManager> spawnedInBossCharacters;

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

    private void LateUpdate()
    {
        // With rendering layers disabled a directional light would illuminate the whole map.
        if (instance != this || !enableEnemyFill || enemyFillIntensity <= 0f ||
            !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline) ||
            !pipeline.useRenderingLayers)
        {
            if (enemyFill && enemyFill.enabled) enemyFill.enabled = false;
            return;
        }

        if (!enemyFill)
        {
            var obj = new GameObject("Enemy Fill Light");
            obj.transform.SetParent(transform, false);
            enemyFill = obj.AddComponent<Light>();
            enemyFill.type = LightType.Directional;
            enemyFill.shadows = LightShadows.None;
            enemyFill.bounceIntensity = 0f;
            enemyFill.GetUniversalAdditionalLightData().renderingLayers = EnemyFillLayer;
        }

        var rotation = Quaternion.Euler(enemyFillRotation);
        if (enemyFill.transform.rotation != rotation) enemyFill.transform.rotation = rotation;
        if (enemyFill.color != enemyFillColor) enemyFill.color = enemyFillColor;
        if (enemyFill.intensity != enemyFillIntensity) enemyFill.intensity = enemyFillIntensity;
        if (!enemyFill.enabled) enemyFill.enabled = true;
    }

    private void OnDisable()
    {
        if (enemyFill) enemyFill.enabled = false;
    }

    public void SpawnCharacter(AICharacterSpawner spawner)
    {
        aiCharacterSpawners.Add(spawner);
        spawner.AttemptToSpawnAICharacter();
    }

    public void AddSpawnedCharacter(AICharacterManager character)
    {
        // Run on every peer. Preserve the regular scene lighting on inactive armor too.
        foreach (var renderer in character.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is SkinnedMeshRenderer || renderer is MeshRenderer)
                renderer.renderingLayerMask |= EnemyFillLayer;
        }

        if (!spawnedInCharacters.Contains(character))
        {
            spawnedInCharacters.Add(character);
        }

        AIBossCharacterManager bossCharacter = character as AIBossCharacterManager;
        if (bossCharacter != null)
        {
            if (!spawnedInBossCharacters.Contains(bossCharacter))
            {
                spawnedInBossCharacters.Add(bossCharacter);
            }
        }
    }

    public void RemoveSpawnedCharacter(AICharacterManager character)
    {
        spawnedInCharacters.Remove(character);
        if (character is AIBossCharacterManager boss)
            spawnedInBossCharacters.Remove(boss);
    }

    public AIBossCharacterManager GetBossCharacterByID(string bossID)
    {
        return spawnedInBossCharacters.FirstOrDefault(boss => boss.bossID == bossID);
    }

    public void SpawnAllCharacters()
    {
        isPerformingLoadingScreenSpawn = true;

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }

        spawnCoroutine = StartCoroutine(SpawnAllCharactersCoroutine());
    }

    private IEnumerator SpawnAllCharactersCoroutine()
    {
        for (int i = 0; i < aiCharacterSpawners.Count; i++)
        {
            AICharacterSpawner spawner = aiCharacterSpawners[i];
            if (spawner != null)
            {
                yield return new WaitForFixedUpdate(); // Wait for the next fixed update before spawning the next character
                spawner.AttemptToSpawnAICharacter();
                yield return null;
            }
        }

        isPerformingLoadingScreenSpawn = false;

        yield return null;
    }

    public void ForceAllAIToReevaluateTargets()
    {
        foreach (var character in spawnedInCharacters)
        {
            if (character == null || character.isDead.Value)
                continue;

            character.aiCharacterCombatManager.currentTarget = null;
            character.currentState = character.idle;
        }
    }

    public void DespawnAllCharacters()
    {
        isPerformingLoadingScreenSpawn = true;

        if (despawnCoroutine != null)
        {
            StopCoroutine(despawnCoroutine);
        }

        despawnCoroutine = StartCoroutine(DespawnAllCharactersCoroutine());
    }

    private IEnumerator DespawnAllCharactersCoroutine()
    {
        foreach (var character in spawnedInCharacters.ToArray())
        {
            if (character != null)
            {
                yield return new WaitForFixedUpdate(); // Wait for the next fixed update before despawning the next character
                character.GetComponent<NetworkObject>().Despawn();
                yield return null; // Wait for the next frame before despawning the next character
            }
        }

        spawnedInCharacters.Clear();
        spawnedInBossCharacters.Clear();

        yield return null;
    }

    public void DisableAllCharacters()
    {

    }

    public void ResetAllCharacters()
    {
        isPerformingLoadingScreenSpawn = true;
        foreach (var character in spawnedInCharacters)
        {
            if (character != null)
            {
                character.aiCharacterInventoryManager.ClearDroppedItem();
            }
        }

        if (resetCoroutine != null)
        {
            StopCoroutine(resetCoroutine);
        }

        resetCoroutine = StartCoroutine(ResetAllCharactersCoroutine());
    }

    private IEnumerator ResetAllCharactersCoroutine()
    {
        isPerformingLoadingScreenSpawn = true;

        for (int i = 0; i < aiCharacterSpawners.Count; i++)
        {
            AICharacterSpawner spawner = aiCharacterSpawners[i];
            if (spawner != null)
            {
                yield return new WaitForFixedUpdate(); // Wait for the next fixed update before spawning the next character
                spawner.ResetSpawnedCharacter();
                yield return null;
            }
        }

        isPerformingLoadingScreenSpawn = false;

        yield return null;
    }

}
