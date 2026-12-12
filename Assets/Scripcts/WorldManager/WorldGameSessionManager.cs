using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Netcode.Transports.SinglePlayer;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System;

public class WorldGameSessionManager : MonoBehaviour
{
    public static WorldGameSessionManager instance;

    [Header("Active Players In Session")]
    public List<PlayerManager> players = new List<PlayerManager>();

    [Header("Respawn Settings")]
    public bool isRespawning = false;

    [Header("Network Session")]
    private const int roomDiscoveryPort = 7778;
    private UdpClient roomDiscoverySocket;

    [Header("Network")]
    public bool isChangingSession { get; private set; }
    public bool joinRoom;
    public bool createRoom;
    public bool closeRoom;
    public bool leaveRoom;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            GetComponent<NetworkManager>().ConnectionApprovalCallback = ApproveConnection;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    #region network session
    private void Update()
    {
        if (joinRoom)
        {
            joinRoom = false;
            StartCoroutine(JoinRoom());
        }

        if (createRoom)
        {
            createRoom = false;
            RequestCreateRoom();
        }

        if (closeRoom)
        {
            closeRoom = false;
            RequestCloseRoom();
        }

        if (leaveRoom)
        {
            leaveRoom = false;
            RequestLeaveRoom();
        }

        CheckRoomDiscovery();
    }

    public bool CheckAllPlayerIsDead()
    {
        if (players.Count == 0)
            return false;

        foreach (var player in players)
        {
            if (player != null && !player.isDead.Value)
            {
                return false;
            }
        }
        return true;
    }

    public IEnumerator ShowRespawnLoadingScreenAfterDelay()
    {
        yield return new WaitForSeconds(6f);

        int graceId = PlayerUIManager.instance
            .playerUISiteOfGraceManager.currentSiteOfGraceID;

        var graces = WorldObjectManager.instance.siteOfGraces;
        var grace = graces.Find(g => g != null && g.siteOfGraceID == graceId);
        if (grace == null || grace.teleportPosition == null)
            grace = graces.Find(g => g != null && g.siteOfGraceID == 0);

        if (grace == null || grace.teleportPosition == null)
        {
            Debug.LogError("找不到有效的复活赐福点");
            isRespawning = false;
            yield break;
        }

        Transform point = grace.teleportPosition;

        var respawningPlayers = players.FindAll(p => p != null && p.IsSpawned && p.isDead.Value);
        foreach (var player in respawningPlayers)
        {
            player.playerNetworkManager.ShowRespawnLoadingScreenRpc();
        }

        yield return null;

        int index = 0;
        foreach (var player in respawningPlayers)
        {
            if (player == null || !player.IsSpawned)
                continue;

            Vector3 position = point.position + point.right * (index * 0.8f);
            player.playerNetworkManager.RespawnAtRpc(position, point.rotation);
            index++;
        }

        // 等房主收到各玩家已经复活的状态。
        while (respawningPlayers.Exists(p => p != null && p.IsSpawned && p.isDead.Value))
            yield return null;

        // 只在房主的协程里重置一次敌人。
        var worldAI = WorldAIManager.instance;
        worldAI.ResetAllCharacters();

        while (worldAI.isPerformingLoadingScreenSpawn)
            yield return null;

        foreach (var player in respawningPlayers)
        {
            if (player != null && player.IsSpawned)
                player.playerNetworkManager.FinishRespawnRpc();
        }

        isRespawning = false;
    }

    private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        var network = NetworkManager.Singleton;

        // 房主信息
        bool isHostPlayer = request.ClientNetworkId == network.LocalClientId;
        PlayerManager hostPlayer = null;
        foreach (var obj in network.SpawnManager.SpawnedObjects.Values)
        {
            if (obj.IsPlayerObject && obj.OwnerClientId == NetworkManager.ServerClientId)
            {
                hostPlayer = obj.GetComponent<PlayerManager>();
                break;
            }
        }

        // 检查房间是否已满
        bool hasRoom = isHostPlayer || network.ConnectedClients.Count < 3; // Allow up to 3 players in the room
        if (!hasRoom)
        {
            response.Reason = "Room is full. Maximum 3 players allowed.";
        }

        response.Approved = hasRoom;
        response.CreatePlayerObject = true;

        if (!isHostPlayer)
        {
            // 如果不是房主，就生成在房主附近
            if (hostPlayer != null)
            {
                response.Position = hostPlayer.transform.position + hostPlayer.transform.right * 2f;
                response.Rotation = hostPlayer.transform.rotation;
            }
        }
    }

    public bool TryStartSinglePlayer()
    {
        var network = NetworkManager.Singleton;
        if (!network || network.ShutdownInProgress)
            return false;

        if (network.IsListening)
            return network.IsHost && network.NetworkConfig.NetworkTransport is SinglePlayerTransport;

        if (!network.TryGetComponent<SinglePlayerTransport>(out var transport))
        {
            Debug.LogError("Single Player Transport is missing.");
            return false;
        }

        network.NetworkConfig.NetworkTransport = transport;
        return network.StartHost();
    }

    internal static void ShowSessionMessage(string message)
    {
        var ui = PlayerUIManager.instance;
        if (ui != null && ui.playerUIPopUpManager != null)
            ui.playerUIPopUpManager.SendMessagePopUp(message);
    }

    private IEnumerator JoinRoom()
    {
        if (isChangingSession)
            yield break;

        var network = NetworkManager.Singleton;
        if (!network || network.ShutdownInProgress)
        {
            Debug.LogWarning("Network Manager is unavailable.");
            ShowSessionMessage("The network session is unavailable.");
            yield break;
        }

        if (network.IsClient && !network.IsHost)
        {
            ShowSessionMessage("You are already in a room.");
            yield break;
        }

        if (network.IsHost && network.NetworkConfig.NetworkTransport is UnityTransport)
        {
            Debug.LogWarning("You are already hosting a room. Close it before joining another.");
            ShowSessionMessage("Close your room before joining another.");
            yield break;
        }

        if (!network.TryGetComponent<UnityTransport>(out var transport))
        {
            Debug.LogError("Unity Transport is missing.");
            ShowSessionMessage("The network transport is unavailable.");
            yield break;
        }

        isChangingSession = true;
        bool waitingForConnectCallback = false;
        try
        {
            ShowSessionMessage("Searching for a room...");
            IPEndPoint room = null;
            yield return FindRoom(result => room = result);

            if (room == null)
            {
                Debug.Log("No available room found to join.");
                ShowSessionMessage("No available room found.");
                yield break;
            }

            if (network.IsHost && network.IsListening)
            {
                if (network.NetworkConfig.NetworkTransport is SinglePlayerTransport)
                {
                    WorldSaveGameManager.instance.SaveHostGame();
                    network.Shutdown();
                }
                else
                {
                    Debug.LogWarning("You are already hosting a room. You cannot join another room while hosting. If you want to join a room, please stop hosting first.");
                    ShowSessionMessage("Close your room before joining another.");
                    yield break;
                }
            }

            while (network.ShutdownInProgress)
                yield return null;

            network.NetworkConfig.NetworkTransport = transport;
            transport.SetConnectionData(room.Address.ToString(), (ushort)room.Port);

            ShowSessionMessage("Room found. Connecting...");
            network.OnClientConnectedCallback += OnJoinRoomConnected;
            network.OnClientDisconnectCallback += OnJoinRoomDisconnected;
            if (!network.StartClient())
            {
                network.OnClientConnectedCallback -= OnJoinRoomConnected;
                network.OnClientDisconnectCallback -= OnJoinRoomDisconnected;
                Debug.LogError("Failed to start client. IsListening is " + network.IsListening + ". Current transport is " + network.NetworkConfig.NetworkTransport.GetType().Name + ".");
                ShowSessionMessage("Could not join the room.");
                yield return ReturnToSinglePlayer();
                yield break;
            }

            waitingForConnectCallback = true;
            Debug.Log("Joining room... Current transport is " + network.NetworkConfig.NetworkTransport.GetType().Name + ". IsListening is " + network.IsListening + ".");
        }
        finally
        {
            if (!waitingForConnectCallback)
                isChangingSession = false;
        }
    }

    private IEnumerator FindRoom(System.Action<IPEndPoint> onFinished)
    {
        var discoveryAddress = new IPEndPoint(IPAddress.Loopback, roomDiscoveryPort);

        using (var socket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
        {
            // 发送信息
            byte[] requestData = Encoding.UTF8.GetBytes("FIND_ROOM");
            socket.Send(requestData, requestData.Length, discoveryAddress);

            var deadline = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (socket.Available > 0)
                {
                    var sender = new IPEndPoint(IPAddress.Any, 0);
                    byte[] responseData;
                    try
                    {
                        responseData = socket.Receive(ref sender);
                    }
                    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionReset)
                    {
                        break;
                    }
                    string reply = Encoding.UTF8.GetString(responseData);

                    // 校验 ROOM_FOUND: 前缀和端口号 端口号必须大于0
                    const string prefix = "ROOM_FOUND:";
                    if (sender.Equals(discoveryAddress) &&
                        reply.StartsWith(prefix) &&
                        ushort.TryParse(reply.Substring(prefix.Length), out ushort gamePort) &&
                        gamePort > 0)
                    {
                        onFinished(new IPEndPoint(sender.Address, gamePort));
                        yield break;
                    }
                }

                yield return null;
            }
        }

        onFinished(null);
    }

    private void StartRoomDiscovery()
    {
        if (roomDiscoverySocket != null)
            return;

        try
        {
            var endPoint = new IPEndPoint(IPAddress.Loopback, roomDiscoveryPort);
            roomDiscoverySocket = new UdpClient(endPoint);
            Debug.Log($"Room discovery started on port {roomDiscoveryPort}.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to start room discovery: {ex.Message}.");
            ShowSessionMessage("Room created, but discovery could not start.");
        }
    }

    private void StopRoomDiscovery()
    {
        if (roomDiscoverySocket == null)
            return;

        roomDiscoverySocket?.Dispose();
        roomDiscoverySocket = null;
        Debug.Log("Room discovery stopped.");
    }

    private void CheckRoomDiscovery()
    {
        if (roomDiscoverySocket == null || roomDiscoverySocket.Available == 0)
            return;

        var sender = new IPEndPoint(IPAddress.Any, 0);
        byte[] requestData = roomDiscoverySocket.Receive(ref sender);
        string request = Encoding.UTF8.GetString(requestData);

        if (request != "FIND_ROOM")
            return;

        byte[] responseData = Encoding.UTF8.GetBytes("ROOM_FOUND:7777");
        roomDiscoverySocket.Send(responseData, responseData.Length, sender);

        Debug.Log($"Replied to room discovery request: {sender}");
    }

    private void OnJoinRoomConnected(ulong clientId)
    {
        var network = NetworkManager.Singleton;
        if (network && network.LocalClientId == clientId)
        {
            Debug.Log("Joined room successfully.");
            ShowSessionMessage("Joined the room.");
            network.OnClientConnectedCallback -= OnJoinRoomConnected;
            network.OnClientDisconnectCallback -= OnJoinRoomDisconnected;
            network.OnClientStopped += OnClientDisconnected;
            isChangingSession = false;
        }
    }

    private void OnJoinRoomDisconnected(ulong clientId)
    {
        var network = NetworkManager.Singleton;
        if (network && network.LocalClientId == clientId)
        {
            string reason = network.DisconnectReason;
            if (string.IsNullOrWhiteSpace(reason))
            {
                Debug.LogWarning("Disconnected from room. No reason provided.");
                ShowSessionMessage("Could not join the room.");
            }
            else
            {
                Debug.LogWarning(reason);
                ShowSessionMessage(reason.Replace("<", "\uFF1C"));
            }
            network.OnClientConnectedCallback -= OnJoinRoomConnected;
            network.OnClientDisconnectCallback -= OnJoinRoomDisconnected;
            StartCoroutine(ReturnToSinglePlayer());
        }
    }

    private void RequestCreateRoom()
    {
        if (isChangingSession)
            return;

        var network = NetworkManager.Singleton;
        if (!network || network.ShutdownInProgress)
        {
            Debug.LogWarning("Network Manager is missing.");
            ShowSessionMessage("The network session is unavailable.");
            return;
        }

        // 如果不是主机或者网络传输不是单人传输，则无法创建房间
        if (!network.IsHost || !(network.NetworkConfig.NetworkTransport is SinglePlayerTransport))
        {
            Debug.LogWarning("You must open a single player session to create a room.");
            ShowSessionMessage("Start a single-player session before creating a room.");
            return;
        }

        isChangingSession = true;
        // Create the room
        Debug.Log("Creating room...");
        StartCoroutine(StopSinglePlayerForRoom(network));
    }

    private void RequestCloseRoom()
    {
        if (isChangingSession)
            return;
        var network = NetworkManager.Singleton;
        if (!network || network.ShutdownInProgress)
        {
            Debug.LogWarning("Network Manager is missing.");
            ShowSessionMessage("The network session is unavailable.");
            return;
        }

        // 如果不是主机或者网络传输不是Unity Transport，则无法关闭房间
        if (!network.IsHost || !(network.NetworkConfig.NetworkTransport is UnityTransport))
        {
            Debug.LogWarning("You must be the host of a room to close it.");
            ShowSessionMessage("Only the host can close the room.");
            return;
        }

        isChangingSession = true;
        Debug.Log("Closing room...");
        StartCoroutine(StopHostForRoom(network));
    }

    private void RequestLeaveRoom()
    {
        if (isChangingSession)
            return;
        var network = NetworkManager.Singleton;
        if (!network || network.ShutdownInProgress)
        {
            Debug.LogWarning("Network Manager is missing.");
            ShowSessionMessage("The network session is unavailable.");
            return;
        }

        // 如果不是客户端或者网络传输不是Unity Transport，则无法离开房间
        if (!(network.IsConnectedClient && !network.IsHost) || !(network.NetworkConfig.NetworkTransport is UnityTransport))
        {
            Debug.LogWarning("You must be a client in a room to leave it.");
            ShowSessionMessage("Only a guest can use Leave. The host closes the room.");
            return;
        }

        isChangingSession = true;
        WorldSaveGameManager.instance.SaveInventory();

        Debug.Log("Leaving room...");
        network.Shutdown();
    }

    private void OnClientDisconnected(bool wasHost)
    {
        var network = NetworkManager.Singleton;
        if (!network)
            return;

        network.OnClientStopped -= OnClientDisconnected;

        if (!wasHost)
        {
            isChangingSession = true;
            Debug.LogWarning("Disconnected from room. You have left the room.");
            ShowSessionMessage("Disconnected from the room. Returning to single player.");
            StartCoroutine(ReturnToSinglePlayer());
        }
    }

    private IEnumerator ReturnToSinglePlayer()
    {
        try
        {
            var network = NetworkManager.Singleton;
            if (!network)
                yield break;

            yield return null;
            while (network.ShutdownInProgress || network.IsListening)
                yield return null;

            if (!TryStartSinglePlayer())
            {
                Debug.LogError("Failed to restore single player session after join failure.");
                ShowSessionMessage("Could not return to single player.");
                yield break;
            }

            network.LocalClient?.PlayerObject?.GetComponent<PlayerManager>()?.LoadGameFromCurrentCharacterData(ref WorldSaveGameManager.instance.currentCharacterData);

            WorldAIManager.instance.SpawnAllCharacters();
        }
        finally
        {
            isChangingSession = false;
        }
    }

    private IEnumerator StopSinglePlayerForRoom(NetworkManager network)
    {
        try
        {
            // 检查是否支持Unity Transport
            if (!network.TryGetComponent<UnityTransport>(out var transport))
            {
                Debug.LogError("Unity Transport is missing.");
                ShowSessionMessage("The network transport is unavailable.");
                yield break;
            }

            WorldSaveGameManager.instance.SaveHostGame();
            network.Shutdown();

            while (network.ShutdownInProgress || network.IsListening)
                yield return null;

            network.NetworkConfig.NetworkTransport = transport;
            Debug.Log("IsListening is " + network.IsListening + ". Single player session stopped. You can now create a room.");
            if (network.StartHost())
            {
                WorldAIManager.instance.SpawnAllCharacters();
                Debug.Log("Room created. Current transport is " + network.NetworkConfig.NetworkTransport.GetType().Name + ". You are now the host. IsHost is " + network.IsHost + ".");
            }
            else
            {
                Debug.LogError("Failed to start host. IsListening is " + network.IsListening + ". Current transport is " + network.NetworkConfig.NetworkTransport.GetType().Name + ".");
                ShowSessionMessage("Could not create the room. Returning to single player.");
                yield return ReturnToSinglePlayer();
                yield break;
            }

            NetworkObject networkPlayer = network.LocalClient?.PlayerObject;
            networkPlayer?.GetComponent<PlayerManager>()?.LoadGameFromCurrentCharacterData(ref WorldSaveGameManager.instance.currentCharacterData);

            ShowSessionMessage("Room created.");
            StartRoomDiscovery();
        }
        finally
        {
            isChangingSession = false;
        }
    }

    private IEnumerator StopHostForRoom(NetworkManager network)
    {
        try
        {
            WorldSaveGameManager.instance.SaveHostGame();
            StopRoomDiscovery();
            network.Shutdown();

            while (network.ShutdownInProgress || network.IsListening)
                yield return null;

            if (!TryStartSinglePlayer())
            {
                Debug.LogError("Failed to restore single player session after closing room.");
                ShowSessionMessage("Could not return to single player.");
                yield break;
            }

            network.LocalClient?.PlayerObject?.GetComponent<PlayerManager>()?.LoadGameFromCurrentCharacterData(ref WorldSaveGameManager.instance.currentCharacterData);

            WorldAIManager.instance.SpawnAllCharacters();
            ShowSessionMessage("Room closed. Returned to single player.");
        }
        finally
        {
            isChangingSession = false;
        }
    }

    #endregion

    #region local session
    public void AddPlayerToActivePlayerList(PlayerManager player)
    {
        if (!players.Contains(player))
        {
            players.Add(player);
        }

        for (int i = players.Count - 1; i >= 0; i--)
        {
            if (players[i] == null)
            {
                players.RemoveAt(i);
            }
        }
    }

    public void RemovePlayerFromActivePlayerList(PlayerManager player)
    {
        if (players.Contains(player))
        {
            players.Remove(player);
        }

        for (int i = players.Count - 1; i >= 0; i--)
        {
            if (players[i] == null)
            {
                players.RemoveAt(i);
            }
        }
    }
    #endregion
}
