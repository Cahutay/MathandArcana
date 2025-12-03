using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "TileAbility", menuName = "Scriptable Objects/Enemy/Abilities/Tilecast")]
public class useTile : EnemyAbilitySO
{
    [Header("Pattern Selection")]
    public TilePattern pattern = TilePattern.Square;

    [Header("Targeting")]
    public TargetingMode targetingMode = TargetingMode.Player;
    [Tooltip("For RandomAroundCaster: how far to search for valid tiles")]
    [Range(1, 10)] public int randomSearchRadius = 5;

    [Header("Damage Parameters")]
    public bool dealsDamage = true;
    public int damage = 1;
    [Tooltip("If true, can damage/affect enemies. If false, only affects player.")]
    public bool canAffectEnemies = false;

    [Header("Healing")]
    public bool healsEnemies = false;
    [Tooltip("Amount of HP to restore to allies")]
    public int healAmount = 5;

    [Header("Visual Effects")]
    [Tooltip("Prefab spawned on affected tiles (attack visual)")]
    public GameObject attackEffectPrefab;
    public float attackEffectDuration = 1f;
    public float spawnDelay = 0.4f;

    [Header("Tile Effect Parameters")]
    public bool applyKnockback = false;
    public int knockbackDistance = 1;

    public bool summonWall = false;
    [Tooltip("Prefab used for summoned walls (separate from attack effect)")]
    public GameObject wallPrefab;
    public int wallDuration = 3;

    [Header("Enemy Summoning")]
    public bool summonEnemy = false;
    [Tooltip("Enemy to summon (separate from EnemyManager's spawn pool)")]
    public EnemyDataSO enemyToSummon;
    [Tooltip("Max number of enemies to summon per cast")]
    [Range(1, 10)] public int maxSummonCount = 3;
    [Tooltip("Only summon on empty walkable tiles")]
    public bool onlySpawnOnEmptyTiles = true;

    [Header("AoE Settings")]
    [Tooltip("Radius for Square/Hollow/Ring patterns")]
    public int aoeRadius = 1;

    [Tooltip("Length for Line/Cross patterns")]
    public int lineLength = 5;

    public override bool CanUse(GameObject enemy, GameObject target, Tilemap tilemap, SituationalContext context)
    {
        if (summonWall && wallPrefab == null)
        {
            Debug.LogWarning($"{abilityName}: summonWall enabled but wallPrefab is null!");
            return false;
        }

        if (summonEnemy && enemyToSummon == null)
        {
            Debug.LogWarning($"{abilityName}: summonEnemy enabled but enemyToSummon is null!");
            return false;
        }

        if (dealsDamage && attackEffectPrefab == null)
        {
            Debug.LogWarning($"{abilityName}: dealsDamage enabled but attackEffectPrefab is null!");
        }

        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);

        // For RandomAroundCaster, we don't need target validation
        if (targetingMode == TargetingMode.RandomAroundCaster)
        {
            if (context.healthPercentage < healthThreshold) return false;
            return true;
        }

        Vector3Int targetCell = tilemap.WorldToCell(target.transform.position);
        int distance = Mathf.Max(Mathf.Abs(targetCell.x - enemyCell.x), Mathf.Abs(targetCell.y - enemyCell.y));

        if (pattern == TilePattern.RingAroundTarget)
        {
            if (distance > range) return false;
        }
        else
        {
            if (distance > range || distance <= 1) return false;
        }

        if (context.healthPercentage < healthThreshold) return false;

        return true;
    }

    public override bool Execute(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetCell = Vector3Int.zero;

        // Determine target cell based on targeting mode
        if (targetingMode == TargetingMode.RandomAroundCaster)
        {
            targetCell = GetRandomEmptyTileAroundCaster(enemyCell, tilemap);
            if (targetCell == Vector3Int.zero)
            {
                Debug.LogWarning($"[{abilityName}] Could not find valid random target tile!");
                return false;
            }
            // Store the random target
            GetOrStoreTarget(enemy, enemy, tilemap); // Store enemy position first
            ClearStoredTarget(enemy);
            StoreForcedTarget(enemy, targetCell);
        }
        else
        {
            targetCell = GetOrStoreTarget(enemy, target, tilemap);
        }

        Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetCell);
        Vector3 targetDirection = targetWorldPos - enemy.transform.position;

        SpriteRenderer sr = enemy.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.flipX = targetDirection.x > 0;
        }

        Animator anim = enemy.GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetTrigger("use");
            Debug.Log($"{enemy.name} triggered 'use' animation for {abilityName}");

            var mono = enemy.GetComponent<MonoBehaviour>();
            if (mono != null)
            {
                mono.StartCoroutine(ExecuteAfterDelay(enemy, target, tilemap, controller, enemyCell, targetCell));
                return true;
            }
        }
        else
        {
            ExecuteTileEffects(enemy, tilemap, controller, enemyCell, targetCell);
            ClearStoredTarget(enemy);
            return true;
        }

        Debug.LogWarning($"{enemy.name} missing MonoBehaviour for coroutine!");
        return false;
    }

    private Vector3Int GetRandomEmptyTileAroundCaster(Vector3Int casterCell, Tilemap tilemap)
    {
        List<Vector3Int> validTiles = new List<Vector3Int>();

        // Search in radius around caster
        for (int x = -randomSearchRadius; x <= randomSearchRadius; x++)
        {
            for (int y = -randomSearchRadius; y <= randomSearchRadius; y++)
            {
                if (x == 0 && y == 0) continue; // Skip caster position

                Vector3Int checkCell = casterCell + new Vector3Int(x, y, 0);

                if (!tilemap.HasTile(checkCell)) continue;

                TileInstance tile = TileManager.Instance?.GetTileInstance(checkCell);
                if (tile == null || tile.tileData == null || !tile.tileData.isWalkable) continue;

                // Check if tile is empty
                if (!tile.hasCharacter && !tile.isReserved && !tile.hasSpawnedObj)
                {
                    validTiles.Add(checkCell);
                }
            }
        }

        if (validTiles.Count == 0) return Vector3Int.zero;

        // Return random valid tile
        return validTiles[Random.Range(0, validTiles.Count)];
    }

    // Helper to force store a specific target position
    private void StoreForcedTarget(GameObject enemy, Vector3Int targetCell)
    {

    }

    private IEnumerator ExecuteAfterDelay(GameObject enemy, GameObject target, Tilemap tilemap, EnemyController controller, Vector3Int enemyCell, Vector3Int storedTargetCell)
    {
        yield return new WaitForSeconds(spawnDelay);

        if (enemy == null) yield break;

        // Execute damage/effects first
        List<Vector3Int> affectedTiles = GetPatternTiles(enemyCell, storedTargetCell, tilemap);
        float finalDamage = controller.enemyData.damage + damage;

        int summonedCount = 0;
        int healedCount = 0;
        List<Vector3Int> wallTilesToSpawn = new List<Vector3Int>(); // Store for later

        foreach (var tile in affectedTiles)
        {
            if (dealsDamage && attackEffectPrefab != null)
            {
                SpawnAttackEffect(tile, tilemap);
            }

            if (dealsDamage)
            {
                DealDamageToTile(tile, tilemap, finalDamage, enemy);
            }

            if (healsEnemies)
            {
                bool healed = HealEnemiesOnTile(tile, tilemap, healAmount, enemy);
                if (healed) healedCount++;
            }

            if (applyKnockback)
            {
                ApplyKnockbackToTile(tile, enemyCell, tilemap);
            }

            // Mark tiles for wall spawning (but don't spawn yet)
            if (summonWall)
            {
                wallTilesToSpawn.Add(tile);
            }

            if (summonEnemy && summonedCount < maxSummonCount)
            {
                bool spawned = SummonEnemyOnTile(tile, tilemap);
                if (spawned) summonedCount++;
            }
        }

      
        yield return new WaitForSeconds(attackEffectDuration);

        
        int wallsSpawned = 0;
        if (summonWall && wallTilesToSpawn.Count > 0)
        {
            foreach (var tile in wallTilesToSpawn)
            {
                bool spawned = SummonWallOnTile(tile, tilemap);
                if (spawned) wallsSpawned++;
            }
        }

        Debug.Log($"{enemy.name} executed {abilityName} ({pattern}) on {affectedTiles.Count} tiles. Summoned: {summonedCount}, Healed: {healedCount}, Walls: {wallsSpawned}");

        // Clear stored target after execution
        ClearStoredTarget(enemy);
    }

    private void ExecuteTileEffects(GameObject enemy, Tilemap tilemap, EnemyController controller, Vector3Int enemyCell, Vector3Int targetCell)
    {
        List<Vector3Int> affectedTiles = GetPatternTiles(enemyCell, targetCell, tilemap);
        float finalDamage = controller.enemyData.damage + damage;

        int summonedCount = 0;
        int healedCount = 0;

        foreach (var tile in affectedTiles)
        {
            if (dealsDamage && attackEffectPrefab != null)
            {
                SpawnAttackEffect(tile, tilemap);
            }

            if (dealsDamage)
            {
                DealDamageToTile(tile, tilemap, finalDamage, enemy);
            }

            if (healsEnemies)
            {
                bool healed = HealEnemiesOnTile(tile, tilemap, healAmount, enemy);
                if (healed) healedCount++;
            }

            if (applyKnockback)
            {
                ApplyKnockbackToTile(tile, enemyCell, tilemap);
            }

            if (summonWall)
            {
                SummonWallOnTile(tile, tilemap);
            }

            if (summonEnemy && summonedCount < maxSummonCount)
            {
                bool spawned = SummonEnemyOnTile(tile, tilemap);
                if (spawned) summonedCount++;
            }
        }

        Debug.Log($"{enemy.name} executed {abilityName} ({pattern}) on {affectedTiles.Count} tiles. Summoned: {summonedCount}, Healed: {healedCount}");
    }

    private List<Vector3Int> GetPatternTiles(Vector3Int enemyCell, Vector3Int targetCell, Tilemap tilemap)
    {
        switch (pattern)
        {
            case TilePattern.Square:
                return AoEShaper.GetSquareAoE(targetCell, aoeRadius);

            case TilePattern.HollowSquare:
                return AoEShaper.GetHollowSquare(enemyCell, aoeRadius);

            case TilePattern.Cross:
                return AoEShaper.GetCrossAoE(enemyCell, lineLength);

            case TilePattern.Line:
                Vector3Int direction = GetCardinalDirection(enemyCell, targetCell);
                return AoEShaper.GetLineStraight(enemyCell, lineLength, direction);

            case TilePattern.RingAroundTarget:
                return AoEShaper.GetRingAroundPoint(targetCell, aoeRadius);

            default:
                return AoEShaper.GetSquareAoE(targetCell, aoeRadius);
        }
    }

    private Vector3Int GetCardinalDirection(Vector3Int from, Vector3Int to)
    {
        Vector3Int diff = to - from;
        int absX = Mathf.Abs(diff.x);
        int absY = Mathf.Abs(diff.y);

        if (absX > absY)
            return diff.x > 0 ? Vector3Int.right : Vector3Int.left;
        else
            return diff.y > 0 ? Vector3Int.up : Vector3Int.down;
    }

    private void SpawnAttackEffect(Vector3Int tile, Tilemap tilemap)
    {
        Vector3 worldPos = tilemap.GetCellCenterWorld(tile);
        GameObject effect = Instantiate(attackEffectPrefab, worldPos, Quaternion.identity);

        if (effect != null)
        {
            Destroy(effect, attackEffectDuration);
        }
    }

    private void DealDamageToTile(Vector3Int tile, Tilemap tilemap, float damageAmount, GameObject attacker)
    {
        Vector3 worldPos = tilemap.GetCellCenterWorld(tile);
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);

        foreach (var hit in hits)
        {
            // Always try to damage player
            var playerResources = hit.GetComponent<PlayerResources>();
            if (playerResources != null)
            {
                playerResources.DamagePlayer((int)damageAmount);
                PlayerMovement.Instance?.InterruptMovementOnDamage();
                Debug.Log($"{attacker.name} dealt {damageAmount} damage to player with {abilityName}");
                continue;
            }

            // Only damage enemies if canAffectEnemies is true
            if (canAffectEnemies)
            {
                var enemyController = hit.GetComponent<EnemyController>();
                if (enemyController != null && hit.gameObject != attacker)
                {
                    enemyController.TakeDamage(damageAmount);
                    Debug.Log($"{attacker.name} dealt {damageAmount} damage to {hit.gameObject.name} (friendly fire)");
                }
            }
        }
    }

    // not fully implemented :)
    private bool HealEnemiesOnTile(Vector3Int tile, Tilemap tilemap, int healAmount, GameObject caster)
    {
        Vector3 worldPos = tilemap.GetCellCenterWorld(tile);
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);

        bool healedSomeone = false;

        foreach (var hit in hits)
        {
            var enemyController = hit.GetComponent<EnemyController>();
            if (enemyController != null && enemyController.instance != null)
            {
                float oldHealth = enemyController.instance.currentHealth;
                float maxHealth = enemyController.enemyData.Mhealth;

                float newHealth = Mathf.Min(oldHealth + healAmount, maxHealth);
                float actualHeal = newHealth - oldHealth;

                if (actualHeal > 0)
                {
                    enemyController.instance.currentHealth = newHealth;

                    // Update healthbar if exists
                    // You might need to add a public UpdateHealthbar method to EnemyController

                    Debug.Log($"{caster.name} healed {hit.gameObject.name} for {actualHeal} HP ({oldHealth} -> {newHealth})");
                    healedSomeone = true;
                }
            }
        }

        return healedSomeone;
    }

    private void ApplyKnockbackToTile(Vector3Int tile, Vector3Int sourceCell, Tilemap tilemap)
    {
        Vector3 worldPos = tilemap.GetCellCenterWorld(tile);
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);

        foreach (var hit in hits)
        {
            var target = hit.gameObject;
            KnockbackManager.Instance?.ApplyKnockback(target, sourceCell, knockbackDistance, tilemap);
            Debug.Log($"Applied knockback to {target.name}");
        }
    }

    private bool SummonWallOnTile(Vector3Int tile, Tilemap tilemap)
    {
        if (wallPrefab == null) { Debug.LogWarning("Wall prefab is null!"); return false; }
        TileInstance tileInstance = TileManager.Instance?.GetTileInstance(tile);
        if (tileInstance == null)
        {
            Debug.Log($"Tile {tile} instance not found");
            return false;
        }
        if (tileInstance.hasSpawnedObj)
        {
            Debug.Log($"Tile {tile} already has spawned object, skipping wall summon");
            return false;
        }

        if (!applyKnockback && tileInstance.hasCharacter)
        {
            Debug.Log($"Tile {tile} has character and knockback is disabled, skipping wall summon");
            return false;
        }

        if (tileInstance.tileData == null || !tileInstance.tileData.isWalkable)
        {
            Debug.Log($"Tile {tile} is not walkable, skipping wall summon");
            return false;
        }

        // Spawn wall
        Vector3 worldPos = tilemap.GetCellCenterWorld(tile);
        GameObject wall = Instantiate(wallPrefab, worldPos, Quaternion.identity);

       
        var enemyController = wall.GetComponent<EnemyController>();
        if (enemyController != null && enemyToSummon != null)
        {
            enemyController.Setup(enemyToSummon, PlayerMovement.Instance?.transform, tilemap, null);
        }
        var summonedWall = wall.GetComponent<SummonedWall>();
        if (summonedWall != null)
        {
            summonedWall.Initialize(wallDuration, tilemap);
            Debug.Log($"Summoned wall at {tile} with {wallDuration} turn duration");
            return true;
        }
        else
        {
            Debug.LogWarning($"Wall prefab missing SummonedWall component!");
            Destroy(wall);
            return false;
        }
    }


    private bool SummonEnemyOnTile(Vector3Int tile, Tilemap tilemap)
    {
        if (enemyToSummon == null)
        {
            Debug.LogWarning($"[SUMMON] Cannot summon - enemyToSummon is null!");
            return false;
        }

        if (EnemyManager.instance == null)
        {
            Debug.LogError($"[SUMMON] EnemyManager instance not found!");
            return false;
        }

        
        if (onlySpawnOnEmptyTiles)
        {
            TileInstance tileInstance = TileManager.Instance?.GetTileInstance(tile);
            if (tileInstance == null || tileInstance.tileData == null || !tileInstance.tileData.isWalkable)
            {
                return false;
            }

            if (tileInstance.hasCharacter || tileInstance.isReserved || tileInstance.hasSpawnedObj)
            {
                return false;
            }
        }

        
        EnemyManager.instance.SpawnEnemyAtPosition(enemyToSummon, tile, tilemap);
        return true;
    }

    public override List<Vector3Int> GetTargetCells(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetCell;

        if (targetingMode == TargetingMode.RandomAroundCaster)
        {
            targetCell = GetRandomEmptyTileAroundCaster(enemyCell, tilemap);
            if (targetCell == Vector3Int.zero)
            {
               
                targetCell = enemyCell;
            }
        }
        else
        {
            targetCell = GetOrStoreTarget(enemy, target, tilemap);
        }

        return GetPatternTiles(enemyCell, targetCell, tilemap);
    }

    public override void OnCooldownComplete(GameObject enemy)
    {
        Debug.Log($"{enemy.name}'s {abilityName} is ready!");
    }
}

public enum TilePattern
{
    Square,          
    HollowSquare,     
    Cross,           
    Line,             
    RingAroundTarget  
}

public enum TargetingMode
{
    Player,              
    RandomAroundCaster, 
    SelfCentered       
}