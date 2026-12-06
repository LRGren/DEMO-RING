using UnityEngine;

[CreateAssetMenu(fileName = "New Network Quick Slot Item", menuName = "Items/Quick Slot Item/Network Item")]
public class NetworkQuickSlotItem : QuickSlotItem
{
    [Header("Item Type")]
    [SerializeField] private NetWorkItemType networkItemType;

    public override void AttemptToUseItem(PlayerManager player)
    {
        if (!CanIUseThisItem(player))
            return;

        player.playerCombatManager.isUsingItem = true;

        // player.playerEffectsManager.activeQuickSlotItemFX = Instantiate(itemModel, player.playerEquipmentManager.rightHandWeaponSlot.transform);

        if (player.IsOwner)
        {
            player.playerAnimatorManager.PlayerTargetActionAnimation(useItemAnimation, true);
            player.playerNetworkManager.HideWeaponsServerRpc();
        }
    }

    public void PerformNetWorkBehavior(PlayerManager player)
    {
        if (!player.IsOwner)
            return;

        var network = WorldGameSessionManager.instance;
        if (network == null)
        {
            Debug.LogWarning("WorldGameSessionManager instance is null. Cannot perform network action.");
            WorldGameSessionManager.ShowSessionMessage("The network session is unavailable.");
            return;
        }

        switch (networkItemType)
        {
            case NetWorkItemType.CreateRoom:
                network.createRoom = true;
                break;
            case NetWorkItemType.JoinRoom:
                network.joinRoom = true;
                break;
            case NetWorkItemType.LeaveRoom:
                network.leaveRoom = true;
                break;
            case NetWorkItemType.CloseRoom:
                network.closeRoom = true;
                break;
            default:
                Debug.LogWarning("Unknown network item type: " + networkItemType);
                WorldGameSessionManager.ShowSessionMessage("This network item cannot be used.");
                break;
        }
    }

    public override bool CanIUseThisItem(PlayerManager player)
    {
        if (!player.IsOwner)
            return false;

        if (player.playerCombatManager.isUsingItem)
            return false;

        if (player.isPerformingAction)
            return false;

        var session = WorldGameSessionManager.instance;
        return session != null && !session.isChangingSession;
    }

}
