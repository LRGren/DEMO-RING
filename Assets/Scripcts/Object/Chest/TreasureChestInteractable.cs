using UnityEngine;
using Unity.Netcode;

public class TreasureChestInteractable : Interactable
{
    public int chestID;
    public int worldItemsLootedID;
    public bool isOpened = false;

    [Header("Treasure")]
    public GameObject treasure;
    public Item treasureItem;
    public int treasureAmount = 1;
    public Transform treasureSpawnPoint;
    public Transform playerOpeningPoint;

    [Header("Animation")]
    public string openAnimationName = "Open_Chest";
    [SerializeField] private AnimationClip openedPose;
    [SerializeField, Min(0f)] private float openingReachOffset = 0.32f;

    private Animation chestAnimation;

    protected override void Awake()
    {
        base.Awake();
        chestAnimation = GetComponentInChildren<Animation>();
    }

    protected override void Start()
    {
        base.Start();

        var saveManager = WorldSaveGameManager.instance;
        var openedChests = saveManager != null ? saveManager.currentCharacterData?.treasureChestsOpened : null;

        isOpened = openedChests != null && openedChests.TryGetValue(chestID, out bool savedOpened) && savedOpened;

        if (isOpened)
        {
            if (!WorldSaveGameManager.instance.currentCharacterData.worldItemsLooted.ContainsKey(worldItemsLootedID))
            {
                WorldSaveGameManager.instance.currentCharacterData.worldItemsLooted.Add(worldItemsLootedID, false);
            }
            else
            {
                if (WorldSaveGameManager.instance.currentCharacterData.worldItemsLooted[worldItemsLootedID] == false)
                {
                    SpawnedTreasureLooted();
                }
            }

            if (openedPose != null && chestAnimation != null)
                chestAnimation.Play(openedPose.name);
        }
    }

    public override void Interact(PlayerManager player)
    {

        if (WorldSaveGameManager.instance.currentCharacterData.treasureChestsOpened.ContainsKey(chestID) && WorldSaveGameManager.instance.currentCharacterData.treasureChestsOpened[chestID])
            return;

        base.Interact(player);

        //Spawn the treasure at the spawn point
        var spawnedTreasure = SpawnedTreasureLooted();

        // 将掉落的物品放到 存档 中
        var localWorldPickUp = spawnedTreasure.GetComponent<LocalWorldPickUp>();
        localWorldPickUp.RefreshFromSave(WorldSaveGameManager.instance.currentCharacterData);

        //Move the player to the opening point
        player.characterController.enabled = false;
        player.transform.position = playerOpeningPoint.position + playerOpeningPoint.forward * openingReachOffset;
        player.transform.rotation = playerOpeningPoint.rotation;
        player.characterController.enabled = true;

        // Play the opening animation
        player.playerAnimatorManager.PlayerTargetActionAnimation(openAnimationName, true);
        chestAnimation.Play();
        var sounds = WorldSoundFXManager.instance;
        if (sounds)
            sounds.PlayInteractionSFX(sounds.chestOpenSFX, treasureSpawnPoint.position);
        player.playerNetworkManager.HideWeaponsServerRpc();

        isOpened = true;
        WorldSaveGameManager.instance.currentCharacterData.treasureChestsOpened[chestID] = true;
        WorldSaveGameManager.instance.SaveTreasureChestOpened(chestID, true);
    }

    public override void OnTriggerEnter(Collider other)
    {
        if (isOpened)
            return;

        base.OnTriggerEnter(other);
    }

    private LocalWorldPickUp SpawnedTreasureLooted()
    {
        GameObject spawnedTreasure = Instantiate(treasure, treasureSpawnPoint.position, Quaternion.identity);
        var pickup = Instantiate<Item>(treasureItem);

        var localWorldPickUp = spawnedTreasure.GetComponent<LocalWorldPickUp>();
        localWorldPickUp.item = pickup;
        localWorldPickUp.itemCount = treasureAmount;
        localWorldPickUp.worldSpawnedLootedItemID = worldItemsLootedID;

        return localWorldPickUp;
    }

}
