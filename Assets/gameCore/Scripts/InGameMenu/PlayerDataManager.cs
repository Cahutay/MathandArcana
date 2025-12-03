using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class PlayerDataManager : MonoBehaviour
{
    public static PlayerDataManager Instance;

    [SerializeField] private PlayerResources playerResources;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI SavedLevelText;
    [SerializeField] private Slider SavedXP;
    [SerializeField] private Slider SavedHealth;
    [SerializeField] private Text SavedHealthText;
    [SerializeField] private Slider SavedMana;
    [SerializeField] private Text SavedManaText;

    [Header("Save Settings")]
    [Tooltip("Scenes where saving is NOT allowed")]
    [SerializeField] private List<string> blockedSaveScenes = new List<string>();

    private int level;
    private int xptonextlevel;
    private int xp;
    private int hp;
    private int maxhp;
    private int mana;
    private int maxmana;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        AutoAssignReferences();
    }

    private void AutoAssignReferences()
    {
        if (playerResources == null)
            playerResources = FindObjectOfType<PlayerResources>();

        SavedLevelText ??= GameObject.Find("Level")?.GetComponent<TextMeshProUGUI>();
        SavedXP ??= GameObject.Find("Experience Bar")?.GetComponent<Slider>();
        SavedHealth ??= GameObject.Find("HP")?.GetComponent<Slider>();
        SavedHealthText ??= GameObject.Find("Health")?.GetComponent<Text>();
        SavedMana ??= GameObject.Find("Mana")?.GetComponent<Slider>();
        SavedManaText ??= GameObject.Find("mana")?.GetComponent<Text>();

        Debug.Log("[PlayerDataManager] Auto-assigned missing references.");
    }

    // ======================
    // SAVE
    // ======================
    public void SaveGame()
    {
        string currentScene = SceneManager.GetActiveScene().name;

        // Check if saving is blocked in this scene
        if (blockedSaveScenes.Contains(currentScene))
        {
            Debug.LogWarning($"Saving is disabled in scene '{currentScene}'.");
            return;
        }

        SaveSystem.SavePlayer(playerResources);
        Debug.Log($"Game Saved in scene '{currentScene}'.");
    }

    // ======================
    // LOAD ENTRY POINT
    // ======================
    public void LoadPlayer()
    {
        PlayerData data = SaveSystem.LoadPlayer();
        if (data == null)
        {
            Debug.LogWarning("No save file found.");
            return;
        }

        StartCoroutine(LoadWithLoadingScene(data));
    }

    // ======================
    // LOAD WITH TEMP LOADING SCENE
    // ======================
    private IEnumerator LoadWithLoadingScene(PlayerData data)
    {
        AsyncOperation loadTemp = SceneManager.LoadSceneAsync("LoadingScreen", LoadSceneMode.Single);
        while (!loadTemp.isDone)
            yield return null;

        yield return new WaitForSeconds(5f); // wait 5 secs

        AsyncOperation loadSave = SceneManager.LoadSceneAsync(data.currentScene, LoadSceneMode.Single);
        while (!loadSave.isDone)
            yield return null;

        yield return null;
        yield return new WaitForSeconds(0.05f);

        RestorePlayerData(data);

        Debug.Log("[PlayerDataManager] Player data fully restored after loading scene: " + data.currentScene);
    }

    // ======================
    // RESTORE PLAYER DATA
    // ======================
    public void RestorePlayerData(PlayerData data)
    {
        playerResources.experienceScript.currentLevel = data.level;
        playerResources.experienceScript.currentXP = data.xp;
        playerResources.healthScript.currentHealth = data.hp;
        playerResources.manaScript.currentMana = data.mana;
        playerResources.experienceScript.XPToNextLevel = data.xptonextlevel;

        PlayerInventory inv = playerResources.GetComponent<PlayerInventory>();
        inv.itemOwned.Clear();

        if (inventoryTab.Instance != null)
        {
            inventoryTab.Instance.EnsureSlotsInitialized();
            inventoryTab.Instance.ForceFullRebuild();
        }

        foreach (InventoryData item in data.inventory)
        {
            ItemSO itemSO = Resources.Load<ItemSO>("Items/" + item.itemID);
            if (itemSO == null)
            {
                Debug.LogWarning("Could not load item: " + item.itemID);
                continue;
            }

            ItemInstance newItem = null;
            if (item.valueData.HasValue)
                newItem = new ItemInstance(itemSO, item.valueData.Value);
            else if (!string.IsNullOrEmpty(item.symbolData))
                newItem = new ItemInstance(itemSO, (operatorType)System.Enum.Parse(typeof(operatorType), item.symbolData));

            if (newItem != null)
            {
                newItem.quantity = item.quantity;
                inv.itemOwned.Add(newItem);
            }
        }

        inventoryTab.Instance?.RefreshInventory();

        PlayerMovement pm = playerResources.GetComponent<PlayerMovement>();
        if (pm != null)
        {
        Vector3 worldPos = data.GetWorldPosition();
        pm.transform.position = worldPos;

        // Convert world → tile position through the main tilemap
        Tilemap map = TileManager.Instance.MainTilemap;
        Vector3Int cell = map.WorldToCell(worldPos);

        pm.ForceSetLastCell(cell);


        }

        level = playerResources.GetCurrentLevel();
        xptonextlevel = playerResources.GetXPToNextLevel();
        xp = playerResources.GetCurrentXP();
        hp = playerResources.GetCurrentHealth();
        maxhp = playerResources.GetMaxHealth();
        mana = playerResources.GetCurrentMana();
        maxmana = playerResources.GetMaxMana();

        if (SavedLevelText != null) SavedLevelText.text = $"{level}";
        if (SavedXP != null) SavedXP.value = (float)xp / xptonextlevel;
        if (SavedHealth != null) SavedHealth.value = (float)hp / maxhp;
        if (SavedHealthText != null) SavedHealthText.text = $"{hp} / {maxhp}";
        if (SavedMana != null) SavedMana.value = (float)mana / maxmana;
        if (SavedManaText != null) SavedManaText.text = $"{mana} / {maxmana}";

        Debug.Log("Game Loaded Fully (Scene + Stats + Inventory)");
    }
}
