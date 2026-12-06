using UnityEngine;
using Unity.Netcode;

public class AIBossCharacterInventoryManager : AICharacterInventoryManager
{
    AIBossCharacterManager aiBossCharacterManager;

    public Item bossDropItem; // The specific item that the boss will drop

    protected override void Awake()
    {
        base.Awake();
        aiBossCharacterManager = GetComponent<AIBossCharacterManager>();
    }

    public override void DropItem()
    {
        if (!aiBossCharacterManager.IsServer)
            return;

        if (bossDropItem == null)
            return;

        foreach (var player in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (player.PlayerObject == null)
                continue;

            PlayerManager client = player.PlayerObject.GetComponent<PlayerManager>();
            if (client == null)
                continue;

            // If we reach here, it means there is a player within 20 units of the AI character.
            // We can proceed to drop the item.
            client.playerNetworkManager.NotifyBossDefeatedRpc(aiBossCharacterManager.bossID, bossDropItem.itemID);
        }
    }
}
