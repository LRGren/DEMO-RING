using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.SinglePlayer;

public class WorldSaveGameManager : MonoBehaviour
{
    public static WorldSaveGameManager instance;

    public PlayerManager player;

    [Header("Save/Load")]
    [SerializeField] private bool saveGame;
    [SerializeField] private bool loadGame;

    [Header("World Scene Index")]
    [SerializeField] private int worldSceneIndex = 1;

    [Header("Save Data Writer")]
    private SaveFileDataWriter saveFileDataWriter;

    [Header("Current Character Data")]
    public CharacterSlot currentCharacterSlotBeingUsed;
    public CharacterSaveData currentCharacterData;
    private string saveFileName;

    [Header("Character Slots")]
    public CharacterSaveData characterSlot01;
    public CharacterSaveData characterSlot02;
    public CharacterSaveData characterSlot03;
    public CharacterSaveData characterSlot04;
    public CharacterSaveData characterSlot05;
    public CharacterSaveData characterSlot06;
    public CharacterSaveData characterSlot07;
    public CharacterSaveData characterSlot08;
    public CharacterSaveData characterSlot09;
    public CharacterSaveData characterSlot10;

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

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
        LoadAllCharacterProfiles();
    }

    private void Update()
    {
        if (saveGame)
        {
            saveGame = false;
            SaveHostGame();
        }

        if (loadGame)
        {
            loadGame = false;
            LoadGame();
        }
    }

    public string DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot slot)
    {
        string fileName = slot.ToString();

        return fileName;
    }

    public bool HasEmptyCharacterSlot()
    {
        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;

        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_01);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_02);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_03);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_04);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_05);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_06);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_07);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_08);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_09);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_10);
        if (!saveFileDataWriter.CheckToSeeIfFileExists()) return true;

        return false;
    }

    public void AttemptToCreateNewGame()
    {
        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_01);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_01;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }
        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_02);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_02;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_03);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_03;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_04);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_04;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_05);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_05;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_06);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_06;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_07);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_07;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_08);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_08;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_09);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_09;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }

        //查看是否已经创建过
        saveFileDataWriter.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_10);
        if (!saveFileDataWriter.CheckToSeeIfFileExists())
        {
            currentCharacterSlotBeingUsed = CharacterSlot.CharacterSlot_10;
            currentCharacterData = new CharacterSaveData();
            NewGame();
            return;
        }


        TitleScreenManager.instance.DisplayNoFreeCharacterSlotsPopUp();
    }

    private void NewGame()
    {
        SaveHostGame();
        LoadWorldScene(worldSceneIndex);
    }

    public void LoadGame()
    {
        saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);

        saveFileDataWriter = new SaveFileDataWriter();

        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
        saveFileDataWriter.saveFileName = saveFileName;

        currentCharacterData = saveFileDataWriter.LoadSaveFile();
        if (currentCharacterData == null)
            return;

        if (!WorldGameSessionManager.instance.TryStartSinglePlayer())
            return;

        LoadWorldScene(worldSceneIndex);
    }

    public void SaveHostGame()
    {
        var network = NetworkManager.Singleton;
        if (!network || !network.IsServer || !player || currentCharacterData == null)
            return;

        saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);

        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
        saveFileDataWriter.saveFileName = saveFileName;

        //传输需要保存的数据
        player.SaveGameToCurrentCharacterData(ref currentCharacterData);

        saveFileDataWriter.CreateNewCharacterSaveFile(currentCharacterData);
    }

    public void SaveInventory()
    {
        /*var network = NetworkManager.Singleton;
        if (!network || network.IsServer || !player || currentCharacterData == null)
            return;*/

        //传输需要保存的数据
        player.SaveInventoryToCurrentCharacterData(ref currentCharacterData);
        player.SaveEquippedWeaponsToCurrentCharacterData(ref currentCharacterData);
        player.SaveQuickSlotItemsToCurrentCharacterData(ref currentCharacterData);
        player.SaveRangedProjectilesToCurrentCharacterData(ref currentCharacterData);
        WriteCurrentCharacterData();
    }

    public void SaveLevelUp()
    {
        if (NetworkManager.Singleton.IsServer)
        {
            SaveHostGame();
            return;
        }

        // Guests keep their own world position and progression.
        player.SaveLevelProgress(currentCharacterData);
        WriteCurrentCharacterData();
    }

    private void WriteCurrentCharacterData()
    {
        var writer = new SaveFileDataWriter();
        writer.saveDataDirectoryPath = Application.persistentDataPath;
        writer.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);

        writer.CreateNewCharacterSaveFile(currentCharacterData);
    }

    public void SaveTreasureChestOpened(int chestID, bool isOpened)
    {
        /*var network = NetworkManager.Singleton;
        if (!network || !network.IsHost || !player || currentCharacterData == null)
            return;*/

        //传输需要保存的数据
        player.SaveTreasureInfoToCurrentCharacterData(ref currentCharacterData, chestID, isOpened);

        var writer = new SaveFileDataWriter();
        writer.saveDataDirectoryPath = Application.persistentDataPath;
        writer.saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);

        writer.CreateNewCharacterSaveFile(currentCharacterData);
    }
    /// <summary>
    /// (临时添加用以测试)保存Boss的觉醒和击败状态
    /// </summary>
    /// <param name="bossID"></param>
    /// <param name="hasBeenAwakened"></param>
    /// <param name="hasBeenDefeated"></param>
    public void SaveBossInfo(string bossID, bool hasBeenAwakened, bool hasBeenDefeated)
    {
        saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);

        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
        saveFileDataWriter.saveFileName = saveFileName;

        //传输需要保存的数据
        player.SaveGameBossInfoToCurrentCharacterData(ref currentCharacterData, bossID, hasBeenAwakened, hasBeenDefeated);

        saveFileDataWriter.CreateNewCharacterSaveFile(currentCharacterData);
    }

    public void SaveDoorOpened(int doorId, bool isOpened)
    {
        // 1. 判断是否为服务器
        if (!NetworkManager.Singleton.IsServer)
            return;

        // 2. 更新 currentCharacterData.doorsOpened
        currentCharacterData.doorsOpened[doorId] = isOpened;

        // 3. 创建 SaveFileDataWriter
        saveFileDataWriter = new SaveFileDataWriter();

        // 4. 设置存档路径和文件名
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;
        saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(currentCharacterSlotBeingUsed);
        saveFileDataWriter.saveFileName = saveFileName;


        // 5. 写入存档
        saveFileDataWriter.CreateNewCharacterSaveFile(currentCharacterData);
    }

    public void DeleteGame(CharacterSlot characterSlot)
    {
        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;

        saveFileName = DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(characterSlot);
        saveFileDataWriter.saveFileName = saveFileName;

        saveFileDataWriter.DeleteSaveFile();
    }

    public void LoadAllCharacterProfiles()
    {
        saveFileDataWriter = new SaveFileDataWriter();
        saveFileDataWriter.saveDataDirectoryPath = Application.persistentDataPath;

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_01);
        characterSlot01 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_02);
        characterSlot02 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_03);
        characterSlot03 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_04);
        characterSlot04 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_05);
        characterSlot05 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_06);
        characterSlot06 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_07);
        characterSlot07 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_08);
        characterSlot08 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_09);
        characterSlot09 = saveFileDataWriter.LoadSaveFile();

        saveFileDataWriter.saveFileName =
            DecideCharacterFileNameBasedOnCharacterSlotBeingUsed(CharacterSlot.CharacterSlot_10);
        characterSlot10 = saveFileDataWriter.LoadSaveFile();
    }

    public void LoadWorldScene(int buildIndex)
    {
        PlayerUIManager.instance.playerUILoadingScreenManager.ActivateLoadingScreen();

        string sceneName = SceneUtility.GetScenePathByBuildIndex(buildIndex);

        // 加载完成后再传送角色，否则地面碰撞体还没生成会掉出地图
        NetworkManager.Singleton.SceneManager.OnLoadComplete += OnWorldSceneLoadComplete;

        NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private void OnWorldSceneLoadComplete(ulong clientId, string sceneName, LoadSceneMode loadSceneMode)
    {
        // 只处理本地玩家自己的加载完成事件（该回调每个 client 都会触发一次）
        if (clientId != NetworkManager.Singleton.LocalClientId)
            return;

        // 用完立即解绑，避免重复触发
        NetworkManager.Singleton.SceneManager.OnLoadComplete -= OnWorldSceneLoadComplete;

        var loaclWorldPickUps = FindObjectsByType<LocalWorldPickUp>(FindObjectsSortMode.None);
        foreach (var localWorldPickUp in loaclWorldPickUps)
        {
            localWorldPickUp.RefreshFromSave(currentCharacterData);
        }

        StartCoroutine(LoadPlayerDataWhenReady(5f));
    }

    private IEnumerator LoadPlayerDataWhenReady(float maxWaitTime)
    {
        // 带超时的等待：用 unscaledDeltaTime，避免暂停/慢动作影响超时判定
        float elapsed = 0f;
        while (player == null && elapsed < maxWaitTime)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (player == null)
        {
            Debug.LogWarning(
                $"[LoadPlayerDataWhenReady] 等待 player 超时({maxWaitTime}s)，跳过加载。");
            LoadWorldScene(worldSceneIndex); // 尝试重新加载场景
            yield break;
        }

        if (currentCharacterData == null)
        {
            Debug.LogWarning(
                "[LoadPlayerDataWhenReady] currentCharacterData 为空，跳过加载。");
            yield break;
        }

        player.LoadGameFromCurrentCharacterData(ref currentCharacterData);
    }

    public int GetWorldSceneIndex()
    {
        return worldSceneIndex;
    }

    public SerializableWeapon GetSerializableWeaponFromWeaponItem(WeaponItem weapon)
    {
        SerializableWeapon serializableWeapon = new SerializableWeapon();
        serializableWeapon.itemID = weapon != null ? weapon.itemID : -1;

        if (weapon != null)
        {
            serializableWeapon.itemName = weapon.itemName;
            serializableWeapon.weaponLevel = weapon.weaponLevel;
        }

        if (weapon != null && weapon.ashOfWar_Action != null)
        {
            serializableWeapon.ashOfWarID = weapon.ashOfWar_Action.itemID;
        }
        else
        {
            serializableWeapon.ashOfWarID = -1;
        }

        return serializableWeapon;
    }

    public SerializableRangedProjectile GetSerializableRangedProjectileFromRangedProjectileItem(RangedProjectileItem projectile)
    {
        SerializableRangedProjectile serializableRangedProjectile = new SerializableRangedProjectile();

        if (projectile == null)
        {
            serializableRangedProjectile.itemID = -1;
            serializableRangedProjectile.ammoAmount = 0;
            return serializableRangedProjectile;
        }
        serializableRangedProjectile.itemID = projectile.itemID;
        serializableRangedProjectile.ammoAmount = projectile.currentAmmoAmount;
        return serializableRangedProjectile;
    }

    public SerializableQuickSlotItem GetSerializableQuickSlotItemFromQuickSlotItem(QuickSlotItem quickSlotItem, PlayerManager player)
    {
        SerializableQuickSlotItem serializableQuickSlotItem = new SerializableQuickSlotItem();

        if (quickSlotItem == null)
        {
            serializableQuickSlotItem.itemID = -1;
            serializableQuickSlotItem.itemCount = 0;
            return serializableQuickSlotItem;
        }

        serializableQuickSlotItem.itemID = quickSlotItem.itemID;
        serializableQuickSlotItem.itemCount = quickSlotItem.GetAmountOfItem(player);
        return serializableQuickSlotItem;
    }
}
