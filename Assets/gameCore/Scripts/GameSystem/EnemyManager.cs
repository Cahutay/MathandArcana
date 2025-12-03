using Codice.Client.Common.GameUI;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.XR;
public class EnemyManager : MonoBehaviour
{
    public static EnemyManager instance;
    [SerializeField] private List<EnemyDataSO> enemyDatas;
    private Transform playerTransform => PlayerMovement.Instance.transform;
    [SerializeField] private ItemGenerator itemGenerator;
    public Tilemap t;
    public TileInstance tileInstance;
    [SerializeField] public bool spawningEnabled = true;
    [SerializeField] private int SpawnCount = 3;
    
    [Header("Boss Spawn Settings")]
    [Tooltip("Drag the Transform/GameObject where bosses should spawn when entering through a boss portal")]
    [SerializeField] public Transform bossSpawnTransform;

    public void Awake()
    {
        if (instance == null)
            instance = this;
        else
           Destroy(gameObject);
    }
    
    private void Start()
    {
        if (PersistentObjectsManager.LastPortalData.IsBossPortal && PersistentObjectsManager.LastPortalData.BossData != null)
        {
            SpawnBossFromPortal();
        }
    }
    
    private void SpawnBossFromPortal()
    {
        if (bossSpawnTransform == null)
        {
            Debug.LogWarning("[EnemyManager] Boss spawn transform is not assigned. Cannot spawn boss from portal.");
            return;
        }
        
        if (t == null)
        {
            Debug.LogWarning("[EnemyManager] Tilemap is not assigned. Cannot spawn boss from portal.");
            return;
        }
        
        EnemyDataSO bossData = PersistentObjectsManager.LastPortalData.BossData;
        string bossName = bossData != null ? bossData.enemyName : "Unknown";
        SpawnBossAtPosition(bossData, bossSpawnTransform.position, t);
        
        Debug.Log($"[EnemyManager] Boss {bossName} spawned at {bossSpawnTransform.position}");
       
        PersistentObjectsManager.LastPortalData.ClearBossData();
    }

    public void CheckAndSpawnEnemies()
    {
        int enemyCount = TurnManager.Instance.getEnemyCount();
        if (spawningEnabled){
            if (enemyCount < SpawnCount)
            {
               EnemyDataSO enemydata = enemyDatas[Random.Range(0, enemyDatas.Count)];
                Vector3Int randomCell = GetRandomWalkableTile(enemydata);
                if (randomCell == Vector3Int.zero)
                {
                    Debug.Log("No valid tile found for enemy spawn.");
                    return;
                }
                
                if (cellReservation(randomCell, enemydata.footprint))
                {
                    Vector3 spawnPos = t.GetCellCenterWorld(randomCell);
                    SpawnEnemy(spawnPos,enemydata);
                    Debug.Log("Spawned enemy at " + randomCell);
                }
                else
                {
                    Debug.Log("Tile " + randomCell + " is occupied or reserved, skipping spawn.");
                }
            }
        }
    }

    public void SpawnEnemyAtPosition(EnemyDataSO enemyData, Vector3Int spawnCell, Tilemap tilemap)
    {
        if (enemyData == null)
        {
            Debug.LogError("[SUMMON] Cannot spawn enemy: enemyData is null!");
            return;
        }

        if (tilemap == null)
        {
            Debug.LogError("[SUMMON] Cannot spawn enemy: tilemap is null!");
            return;
        }

        // Validate spawn position
        bool isValid = true;
        foreach (var cell in enemyData.footprint.getprints(spawnCell))
        {
            if (!tilemap.HasTile(cell))
            {
                isValid = false;
                break;
            }

            TileDataSO tileData = TileManager.Instance?.callRep(cell);
            TileInstance tileInstance = TileManager.Instance?.GetTileInstance(cell);

            if (tileData == null || !tileData.isWalkable)
            {
                isValid = false;
                break;
            }

            if (tileInstance != null && (tileInstance.hasCharacter || tileInstance.isReserved))
            {
                isValid = false;
                break;
            }
        }

        if (!isValid)
        {
            Debug.LogWarning($"[SUMMON] Cannot spawn {enemyData.enemyName} at {spawnCell} - position blocked!");
            return;
        }
        Vector3 worldPos = tilemap.GetCellCenterWorld(spawnCell);
        GameObject enemyPrefab = enemyData.enemyPrefab;
        GameObject enemyInstance = Instantiate(enemyPrefab, worldPos, Quaternion.identity);

        EnemyController controller = enemyInstance.GetComponent<EnemyController>();
        ItemInstance itemDrop = itemGenerator != null ? itemGenerator.GenerateItem() : null;

        if (controller != null)
        {
            controller.Setup(enemyData, playerTransform, tilemap, itemDrop);

            // Mark tiles as occupied
            foreach (var cell in enemyData.footprint.getprints(spawnCell))
            {
                TileInstance tile = TileManager.Instance.GetTileInstance(cell);
                if (tile != null)
                {
                    tile.hasCharacter = true;
                    tile.isReserved = false;
                }
            }

            Debug.Log($"[SUMMON] Spawned {enemyData.enemyName} at {spawnCell}");
        }
        else
        {
            Debug.LogError($"[SUMMON] Enemy prefab missing EnemyController component!");
            Destroy(enemyInstance);
        }
    }


    public void SpawnBossAtPosition(EnemyDataSO bossData, Vector3 spawnPosition, Tilemap tilemap)
    {
        if (bossData == null)
        {
            Debug.LogError("[EnemyManager] Cannot spawn boss: bossData is null!");
            return;
        }
        
        if (tilemap == null)
        {
            Debug.LogError("[EnemyManager] Cannot spawn boss: tilemap is null!");
            return;
        }
        
        Vector3Int spawnCell = tilemap.WorldToCell(spawnPosition);
        if (!IsValidBossSpawnPosition(spawnCell, bossData, tilemap))
        {
            Debug.LogWarning($"[EnemyManager] Boss spawn position {spawnCell} is invalid. Trying to find nearby valid position...");
            Vector3Int validCell = FindNearbyValidSpawnPosition(spawnCell, bossData, tilemap);
            if (validCell != Vector3Int.zero)
            {
                spawnCell = validCell;
                spawnPosition = tilemap.GetCellCenterWorld(spawnCell);
                Debug.Log($"[EnemyManager] Found valid boss spawn position at {spawnCell}");
            }
            else
            {
                Debug.LogError($"[EnemyManager] Could not find valid spawn position for boss {bossData.enemyName}!");
                return;
            }
        }
        SpawnEnemy(spawnPosition, bossData);

        foreach (var cell in bossData.footprint.getprints(spawnCell))
        {
            TileInstance tile = TileManager.Instance.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = true; 
                tile.isReserved = false;   
            }
        }
        Debug.Log($"[EnemyManager] Boss {bossData.enemyName} spawned at {spawnCell} (world: {spawnPosition})");
    }
    
    private bool IsValidBossSpawnPosition(Vector3Int spawnCell, EnemyDataSO bossData, Tilemap tilemap)
    {
        foreach (var cell in bossData.footprint.getprints(spawnCell))
        {
            if (!tilemap.HasTile(cell))
                return false;
                
            TileDataSO tileData = TileManager.Instance?.callRep(cell);
            TileInstance tileInstance = TileManager.Instance?.GetTileInstance(cell);
            
            if (tileData == null || !tileData.isWalkable)
                return false;
                
            if (tileInstance != null && (tileInstance.hasCharacter || tileInstance.isReserved))
                return false;
        }
        
        return true;
    }
    
    private Vector3Int FindNearbyValidSpawnPosition(Vector3Int centerCell, EnemyDataSO bossData, Tilemap tilemap, int searchRadius = 5)
    {
        for (int radius = 1; radius <= searchRadius; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Abs(x) == radius || Mathf.Abs(y) == radius)
                    {
                        Vector3Int candidate = centerCell + new Vector3Int(x, y, 0);
                        if (IsValidBossSpawnPosition(candidate, bossData, tilemap))
                        {
                            return candidate;
                        }
                    }
                }
            }
        }
        
        return Vector3Int.zero; // No valid position found
    }

        

    private Vector3Int GetRandomWalkableTile(EnemyDataSO enemydata)
    {
        List<Vector3Int> validCells = new List<Vector3Int>();
        BoundsInt bounds = t.cellBounds;
        Vector3Int playerCell = t.WorldToCell(playerTransform.position);

        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int origin = new Vector3Int(x, y, 0);
                bool fits = true;
                foreach (var cell in enemydata.footprint.getprints(origin))
                {
                    TileDataSO tileData = TileManager.Instance.callRep(cell);
                    TileInstance tileInstance = TileManager.Instance.GetTileInstance(cell);
                    if (tileInstance == null || !tileData.isWalkable|| tileInstance.hasCharacter || tileInstance.isReserved || cell == playerCell)
                    {
                        fits = false;
                        break;
                    }
                }
                if(fits)validCells.Add(origin);
            }
        }

        if (validCells.Count == 0)
        {
            Debug.LogWarning("No valid walkable, unoccupied tiles found.");
            return Vector3Int.zero;
        }
        return validCells[Random.Range(0, validCells.Count)];
    }


    private void SpawnEnemy(Vector3 position, EnemyDataSO ene)
    {
       
        GameObject enemyPrefab = ene.enemyPrefab;
        GameObject enemySet = Instantiate(enemyPrefab, position, Quaternion.identity);
        EnemyController controller = enemySet.GetComponent<EnemyController>();
        ItemInstance itemDrop = itemGenerator.GenerateItem();

        if (controller != null)
        {
            controller.Setup(ene, playerTransform, t, itemDrop);
        }
    }
    public bool cellReservation(Vector3Int origincell, footsprint fp, Vector3Int ignoreOrigin = default)
    {
        var ignoreCells = new HashSet<Vector3Int>();
        if (ignoreOrigin != default)
        {
            var ignoreList = fp.getprints(ignoreOrigin);
            ignoreCells = new HashSet<Vector3Int>(ignoreList);
            Debug.Log($"[RESERVATION] Ignoring {ignoreCells.Count} cells from origin {ignoreOrigin}:");
            foreach (var c in ignoreList)
            {
                Debug.Log($"  - Ignore cell: {c}");
            }
        }

        var targetCells = fp.getprints(origincell);
        Debug.Log($"[RESERVATION] Checking {targetCells.Count} target cells for {origincell}:");

        foreach (var cell in targetCells)
        {
            TileInstance tileInstance = TileManager.Instance.GetTileInstance(cell);
            if (tileInstance == null)
            {
                return false;
            }
            if (ignoreCells.Contains(cell))
            {
                Debug.Log($"[RESERVATION] Skipping cell {cell} (part of current position)");
                continue;
            }
            if (tileInstance.isReserved || tileInstance.hasCharacter)
            {
                Debug.Log($"[RESERVATION] Cell {cell} is occupied (reserved:{tileInstance.isReserved}, hasChar:{tileInstance.hasCharacter})");
                return false;
            }
        }

        foreach (var cell in targetCells)
        {
            TileInstance tileInstance = TileManager.Instance.GetTileInstance(cell);
            if (tileInstance != null)
                tileInstance.isReserved = true;
        }
        Debug.Log($"[RESERVATION]Successfully reserved {origincell} with {fp.width}x{fp.height} footprint");
        return true;
    }
    public void ClearReservationsAndOccupation()
    {

        Vector3Int? playerCell = null;
        if (PlayerMovement.Instance != null && TileManager.Instance != null)
        {
            playerCell = TileManager.Instance.MainTilemap.WorldToCell(PlayerMovement.Instance.transform.position);
        }
        
        foreach (var tile in TileManager.Instance.instancesTile.Values)
        {
            tile.isReserved = false;
            if (playerCell.HasValue && tile.cellPos == playerCell.Value)
            {
                continue; 
            }
            tile.hasCharacter = false;
        }
    }
    public void UpdateOccupation(List<EnemyController> enemies)
    {
        foreach (var enemy in enemies)
        {
            Vector3Int cell = t.WorldToCell(enemy.transform.position);
            foreach(var occell in enemy.enemyData.footprint.getprints(cell))
            {
                TileInstance tileInstance = TileManager.Instance.GetTileInstance(occell);
                if (tileInstance != null)
                {
                    tileInstance.hasCharacter = true;
                    tileInstance.isReserved = false;
                }
            }
          
        }
    }
   
}


