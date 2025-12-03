using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using System.Collections;
using UnityEngine.Tilemaps;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    TileInstance tileInstance;
    public enum Turn { Player, Enemy }
    public Turn CurrentTurn { get; private set; } = Turn.Player;

    private List<EnemyController> enemies = new List<EnemyController>();
    private EnemyManager enemyManager;

    private PlayerSpellController player;
    private QuickCastSlot quickCastSlot;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        enemyManager = EnemyManager.instance;
        if (enemyManager == null)
            Debug.LogError("EnemyManager not found in the scene.");

        player = Object.FindFirstObjectByType<PlayerSpellController>();
        quickCastSlot = Object.FindFirstObjectByType<QuickCastSlot>();
    }

    public void RegisterEnemy(EnemyController enemy)
    {
        if (!enemies.Contains(enemy))
            enemies.Add(enemy);
    }

    public void UnregisterEnemy(EnemyController enemy)
    {
        if (enemies.Contains(enemy))
            enemies.Remove(enemy);
    }

    public int getEnemyCount()
    {
        return enemies.Count;
    }

    public List<EnemyController> GetAllEnemies()
    {
        return new List<EnemyController>(enemies);
    }

    public void EndPlayerTurn()
    {
        if (player != null)
        {
            player.TickAllCooldowns();

            if (TileManager.Instance != null && player.transform != null)
            {
                Vector3Int playerpos = TileManager.Instance.MainTilemap.WorldToCell(player.transform.position);
                tileInstance = TileManager.Instance.GetTileInstance(playerpos);

                if (tileInstance != null)
                    tileInstance.hasCharacter = true;

                if (tileInstance != null && tileInstance.hasItem)
                    tileInstance.itemOnTile?.onPickUp(player.gameObject);
            }

            BlockPlayerInput();
        }

        if (quickCastSlot != null && player?.equippedSpellInstance != null)
            quickCastSlot.QCSetup(player.equippedSpellInstance);

        enemyManager.CheckAndSpawnEnemies();
        CurrentTurn = Turn.Enemy;
        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        // Reserve enemy footprints
        foreach (var enemy in enemies)
        {

            if (enemy == null || enemy.gameObject == null) continue;
            if (!SafeEnemyData(enemy)) continue;

            Tilemap tm = SafeTilemap(enemy);
            if (tm == null) continue;

            Vector3Int origin = tm.WorldToCell(enemy.transform.position);
            var footprint = SafeFootprint(enemy);

            foreach (var cell in footprint.getprints(origin))
            {
                TileInstance tile = TileManager.Instance.GetTileInstance(cell);
                if (tile != null)
                    tile.isReserved = true;
            }
        }

        // Enemy turn loop
        var enemiesCopy = new List<EnemyController>(enemies);

        foreach (var enemy in enemiesCopy)
        {
            if (enemy == null || enemy.gameObject == null)
            {
                Debug.Log("[TURN] Skipping destroyed enemy");
                continue;
            }

            if (!SafeEnemyData(enemy)) continue;

            enemy.TickStatusEffects();

            if (enemy == null || enemy.gameObject == null)
            {
                Debug.Log("[TURN] Enemy died from status effects - skipping rest of turn");
                continue;
            }
            enemy.TickAbilityCooldowns();
            enemy.TakeTurn();

            yield return new WaitUntil(() => enemy == null || !enemy.isAction);

            // CHECK AGAIN 
            if (enemy == null || enemy.gameObject == null)
            {
                Debug.Log("[TURN] Enemy was destroyed during turn");
                continue;
            }

            Tilemap tm = SafeTilemap(enemy);
            if (tm == null) continue;

            Vector3Int cell = tm.WorldToCell(enemy.transform.position);
            var footprint = SafeFootprint(enemy);

            foreach (var c in footprint.getprints(cell))
            {
                TileInstance tile = TileManager.Instance.GetTileInstance(c);
                if (tile != null)
                {
                    tile.hasCharacter = true;
                    tile.isReserved = false;
                }
            }

            yield return new WaitForSeconds(enemies.Count > 3 ? 0.09f : 0.1f);
        }

        // Final cleanup - only for surviving enemies
        foreach (var enemy in enemies)
        {
            if (enemy == null || enemy.gameObject == null) continue;
            if (!SafeEnemyData(enemy)) continue;

            Tilemap tm = SafeTilemap(enemy);
            if (tm == null) continue;

            Vector3Int cell = tm.WorldToCell(enemy.transform.position);
            var footprint = SafeFootprint(enemy);

            foreach (var c in footprint.getprints(cell))
            {
                TileInstance tile = TileManager.Instance.GetTileInstance(c);
                if (tile != null)
                {
                    tile.hasCharacter = true;
                    tile.isReserved = false;
                }
            }
        }

        yield return new WaitForSeconds(0.05f);

        // Return turn to player
        CurrentTurn = Turn.Player;

        var playerResources = player?.GetComponent<PlayerResources>();
        playerResources?.RegenerateTurnResources();

        UnblockPlayerInput();

        if (player != null && TileManager.Instance != null)
        {
            Vector3Int playerpos = TileManager.Instance.MainTilemap.WorldToCell(player.transform.position);
            TileInstance tileInstance = TileManager.Instance.GetTileInstance(playerpos);
            if (tileInstance != null)
                tileInstance.hasCharacter = false;
        }
    }

    // -------------------------------------------------------
    // PLAYER INPUT
    // -------------------------------------------------------
    public void UnblockPlayerInput()
    {
        var movement = Object.FindFirstObjectByType<PlayerMovement>();
        if (movement != null)
            movement.inputBlocked = false;
    }

    public void BlockPlayerInput()
    {
        var movement = Object.FindFirstObjectByType<PlayerMovement>();
        if (movement != null)
            movement.inputBlocked = true;
    }

    // -------------------------------------------------------
    // SAFETY HELPERS (IMPORTANT)
    // -------------------------------------------------------

    private bool SafeEnemyData(EnemyController e)
    {
        if (e.enemyData == null)
        {
            Debug.LogWarning($"Enemy '{e.name}' has NO enemyData! Skipping turn.");
            return false;
        }
        return true;
    }

    private Tilemap SafeTilemap(EnemyController e)
    {
        if (e.tilemap != null)
            return e.tilemap;

        // Auto-locate fallback tilemap
        e.tilemap = Object.FindFirstObjectByType<Tilemap>();

        if (e.tilemap == null)
        {
            Debug.LogWarning($"Enemy '{e.name}' has NO tilemap yet. Delaying enemy action.");
            return null;
        }

        return e.tilemap;
    }

    private footsprint SafeFootprint(EnemyController e)
    {
        // footprint is missing → default to 1x1
        if (e.enemyData.footprint.width <= 0)
            return new footsprint { width = 1, height = 1 };

        return e.enemyData.footprint;
    }
}
