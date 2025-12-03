using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

[System.Serializable]
public class PlayerData
{
    public int hp;
    public int mana;
    public int level;
    public int xp;
    public int xptonextlevel;

    public string currentScene;

    // OLD TILE POSITION (KEPT for compatibility)
    public int tileX;
    public int tileY;
    public int tileZ;

    // NEW — Exact world position (FIXES player shifting issues)
    public float posX;
    public float posY;
    public float posZ;

    public List<InventoryData> inventory = new List<InventoryData>();

    public PlayerData(PlayerResources player)
    {
        // ======================
        // Stats
        // ======================
        level = player.experienceScript.currentLevel;
        xp = player.experienceScript.CurrentXP;
        hp = player.healthScript.currentHealth;
        mana = player.manaScript.currentMana;
        xptonextlevel = player.experienceScript.XPToNextLevel;

        // ======================
        // Exact world position (fix)
        // ======================
        Vector3 p = player.transform.position;
        posX = p.x;
        posY = p.y;
        posZ = p.z;

        // ======================
        // Tilemap position (legacy)
        // ======================
        var pm = player.GetComponent<PlayerMovement>();
        if (pm != null)
        {
            tileX = pm.LASTcellpos.x;
            tileY = pm.LASTcellpos.y;
            tileZ = pm.LASTcellpos.z;
        }

        currentScene = SceneManager.GetActiveScene().name;

        // ======================
        // Inventory
        // ======================
        var inv = player.GetComponent<PlayerInventory>().itemOwned;
        foreach (var item in inv)
        {
            InventoryData savedItem = new InventoryData
            {
                itemID = item.item.name,
                quantity = item.quantity
            };

            if (item.valueData.HasValue)
                savedItem.valueData = item.valueData.Value;

            if (item.symbolData.HasValue)
                savedItem.symbolData = item.symbolData.Value.ToString();

            inventory.Add(savedItem);
        }
    }

    // Legacy tile position
    public Vector3Int GetTilePosition()
    {
        return new Vector3Int(tileX, tileY, tileZ);
    }

    // NEW — World position restore helper
    public Vector3 GetWorldPosition()
    {
        return new Vector3(posX, posY, posZ);
    }
}
