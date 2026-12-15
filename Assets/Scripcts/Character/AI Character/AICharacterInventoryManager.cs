using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class AICharacterInventoryManager : CharacterInventoryManager
{
    protected AICharacterManager aiCharacterManager;

    [Header("Loot Chance")]
    public int dropItemChance = 50;
    [SerializeField] private List<Item> lootItems = new List<Item>();

    [System.Serializable]
    public class LootEntry
    {
        public Item item;
        [Range(0, 100)] public int chance = 50;
        [Min(1)] public int quantity = 1;
    }

    private List<LootEntry> lootOverride;

    public void SetLootOverride(List<LootEntry> entries)
    {
        lootOverride = entries;
    }

    private GameObject droppedItem;

    protected override void Awake()
    {
        base.Awake();

        aiCharacterManager = GetComponent<AICharacterManager>();
    }

    public virtual void DropItem()
    {
        if (!aiCharacterManager.IsServer)
            return;

        if (lootOverride == null && (lootItems == null || lootItems.Count == 0))
            return;

        foreach (var player in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (player.PlayerObject == null)
                continue;

            PlayerManager client = player.PlayerObject.GetComponent<PlayerManager>();
            if (client == null)
                continue;

            if (Vector3.Distance(client.transform.position, transform.position) > 20f)
                continue;

            if (lootOverride != null)
            {
                foreach (var entry in lootOverride)
                    if (entry != null && entry.item != null && Random.Range(0, 100) < entry.chance)
                        SendDrop(client, entry.item, Mathf.Max(1, entry.quantity));
            }
            else if (Random.Range(0, 100) < dropItemChance)
            {
                SendDrop(client, lootItems[Random.Range(0, lootItems.Count)]);
            }

            /*Item itemToDrop = lootItems[Random.Range(0, lootItems.Count)];
            droppedItem = Instantiate(WorldItemDatabase.instance.characterDropPickUpItemPrefab);
            droppedItem.transform.position = transform.position;

            PickUpItemInteractable pickUpItemInteractable = droppedItem.GetComponent<PickUpItemInteractable>();

            pickUpItemInteractable.item = itemToDrop;
            // Initialize the spawn state before Netcode binds the drop's variables.
            pickUpItemInteractable.itemID.Reset(itemToDrop.itemID);
            pickUpItemInteractable.itemPosition.Reset(transform.position);
            pickUpItemInteractable.droppingCreatureID.Reset(aiCharacterManager.NetworkObjectId);
            pickUpItemInteractable.GetComponent<NetworkObject>().Spawn();*/
        }
    }

    private void SendDrop(PlayerManager client, Item item, int quantity = 0)
    {
        if (item == null || item is WeaponItem)
            return;

        Vector3 position = transform.position + new Vector3(Random.Range(-1f, 1f), 0.1f, Random.Range(-1f, 1f));
        client.playerNetworkManager.SendPersonalDrop(item.itemID, position, quantity);
    }

    public void ClearDroppedItem()
    {
        if (droppedItem != null)
        {
            Destroy(droppedItem);
        }
    }

}
