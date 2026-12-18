using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class DoorInteractable : Interactable
{
    public Transform centerTransform;
    public List<Transform> enableDirectionTransform;

    public int doorId;
    public NetworkVariable<bool> isOpened = new(false);

    [Header("Door Animation")]
    public Animator doorAnimator;
    public string openedAnimationName = "Opened";

    public string playerOpenDoorAnimationName = "Open_Door_R";

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            // 从存档读取门的状态
            if (WorldSaveGameManager.instance.currentCharacterData.doorsOpened.ContainsKey(doorId))
            {
                isOpened.Value = WorldSaveGameManager.instance.currentCharacterData.doorsOpened[doorId];
            }
        }

        isOpened.OnValueChanged += OnDoorOpenedChanged;

        if (isOpened.Value)
        {
            // 恢复已经打开的门
            doorAnimator.Play(openedAnimationName);
            interactableCollider.enabled = false;
        }
    }

    private void OnDoorOpenedChanged(bool oldValue, bool newValue)
    {
        if (!newValue)
            return;
        // 播放开门动画
        doorAnimator.SetTrigger("Open");
        var sounds = WorldSoundFXManager.instance;
        if (sounds)
            sounds.PlayInteractionSFX(sounds.doorOpenSFX, centerTransform ? centerTransform.position : doorAnimator.transform.position);

        // 关闭交互
        interactableCollider.enabled = false;

        var localPlayer = NetworkManager.Singleton.LocalClient.PlayerObject;

        if (localPlayer != null)
        {
            var player = localPlayer.GetComponent<PlayerManager>();
            player.playerInteractionManager.RemoveInteractable(this);
        }
    }

    public override void OnNetworkDespawn()
    {
        isOpened.OnValueChanged -= OnDoorOpenedChanged;

        base.OnNetworkDespawn();
    }

    public override void Interact(PlayerManager player)
    {
        if (!player.IsOwner)
            return;

        RequestOpenDoorServerRpc();
    }

    bool IsInAllowedDirection(PlayerManager player)
    {
        if (enableDirectionTransform == null || enableDirectionTransform.Count == 0)
            return false;

        if (player == null || centerTransform == null)
            return false;

        Vector3 playerDirection = player.transform.position - centerTransform.position;
        playerDirection.y = 0f;

        // 玩家几乎在中心点，方向无意义
        if (playerDirection.sqrMagnitude < 0.0001f)
            return false;

        playerDirection.Normalize();

        foreach (Transform direction in enableDirectionTransform)
        {
            if (direction == null)
                continue;

            Vector3 directionToCheck = direction.position - centerTransform.position;
            directionToCheck.y = 0f;

            if (directionToCheck.sqrMagnitude < 0.0001f)
                continue;

            directionToCheck.Normalize();

            // cos(60°) = 0.5，夹角小于 60° 视为允许方向
            if (Vector3.Dot(playerDirection, directionToCheck) > 0.5f)
                return true;
        }

        return false;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestOpenDoorServerRpc(RpcParams rpcParams = default)
    {
        if (isOpened.Value)
            return;

        ulong clientID = rpcParams.Receive.SenderClientId;

        // 根据 clientID 获取请求开门的玩家
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientID, out var client))
            return;

        if (client.PlayerObject == null)
            return;

        var playerOpeningDoor = client.PlayerObject.GetComponent<PlayerManager>();

        // 验证开门方向
        if (!IsInAllowedDirection(playerOpeningDoor))
        {
            PlayerUIManager.instance.playerUIPopUpManager.SendMessagePopUp("Does not open from this side");
            return;
        }

        PlayOpenDoorAnimationRpc(RpcTarget.Single(clientID, RpcTargetUse.Temp));

        // 修改门的状态
        isOpened.Value = true;

        // 保存开门记录
        WorldSaveGameManager.instance.SaveDoorOpened(doorId, true);
    }

    [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
    private void PlayOpenDoorAnimationRpc(RpcParams rpcParams = default)
    {
        // 获取本地玩家
        var localPlayer = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (localPlayer == null)
            return;
        var player = localPlayer.GetComponent<PlayerManager>();

        // 调用 PlayerTargetActionAnimation
        player.characterAnimatorManager.PlayerTargetActionAnimation(playerOpenDoorAnimationName, true);
    }

}
