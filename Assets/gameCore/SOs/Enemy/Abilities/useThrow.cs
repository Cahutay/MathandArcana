using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "ThrowAbility", menuName = "Scriptable Objects/Enemy/Abilities/Throw")]
public class useThrow : EnemyAbilitySO
{
    [Header("Pattern Selection")]
    public ProjectilePattern pattern = ProjectilePattern.Single;

    [Header("Projectile Parameters")]
    public GameObject projectilePrefab;
    public float projectileSpeed = 5f;
    public int damage = 1;
    public float spawnDelay = 0.4f;

    [Header("Projectile Size")]
    [Tooltip("Width of projectile perpendicular to direction of travel")]
    [Range(1, 5)] public int projectileWidth = 1;

    [Header("Collision")]
    [Tooltip("Should projectile collide with tilemP obstacles")]
    public bool canCollideWithObstacles = true;
    [Tooltip("banga?")]
    public bool canCollideWithSummonedWalls = true;

    [Header("AoE Settings")]
    [Tooltip("on impact")]
    [Range(0, 3)] public int aoeRadius = 0;

    [Header("Multi-Projectile Settings")]
    [Tooltip("Number of projectiles for Wave/Barrage patterns")]
    [Range(1, 8)] public int projectileCount = 4;

    [Tooltip("For MultiLine pattern: number of parallel lines")]
    [Range(1, 5)] public int lineCount = 3;
    [Tooltip("For MultiLine pattern: gap size between lines")]
    [Range(0, 3)] public int gapSize = 1;

    [Tooltip("Delay during spawn (0 = instang)")]
    [Range(0f, 0.5f)] public float staggerDelay = 0f;

    public override bool CanUse(GameObject enemy, GameObject target, Tilemap tilemap, SituationalContext context)
    {
        if (projectilePrefab == null) return false;

        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetCell = tilemap.WorldToCell(target.transform.position);

        int distance = Mathf.Max(Mathf.Abs(targetCell.x - enemyCell.x), Mathf.Abs(targetCell.y - enemyCell.y));

        if (distance > range || distance <= 1) return false;

        if (requiresLineOfSight && pattern == ProjectilePattern.Single)
        {
            if (!HasClearLineOfSight(enemyCell, targetCell, tilemap))
            {
                Debug.Log($"[PROJECTILE] No line of sight to target - obstacles blocking path");
                return false;
            }
        }

        if (context.healthPercentage < healthThreshold) return false;

        return true;
    }

    private bool HasClearLineOfSight(Vector3Int from, Vector3Int to, Tilemap tilemap)
    {
        List<Vector3Int> lineCells = GetLineOfCells(from, to);

        for (int i = 1; i < lineCells.Count - 1; i++)
        {
            Vector3Int cell = lineCells[i];
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);

            if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
            {
                Debug.Log($"[LOS] Blocked by wall at {cell}");
                return false;
            }
            if (canCollideWithSummonedWalls && tile.hasSpawnedObj)
            {
                Debug.Log($"[LOS] Blocked by summoned object at {cell}");
                return false;
            }
        }

        return true;
    }

    private List<Vector3Int> GetLineOfCells(Vector3Int start, Vector3Int end)
    {
        List<Vector3Int> line = new List<Vector3Int>();

        int x = start.x;
        int y = start.y;
        int dx = Mathf.Abs(end.x - start.x);
        int dy = Mathf.Abs(end.y - start.y);
        int sx = start.x < end.x ? 1 : -1;
        int sy = start.y < end.y ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            line.Add(new Vector3Int(x, y, 0));

            if (x == end.x && y == end.y) break;

            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y += sy;
            }
        }

        return line;
    }

    public override List<Vector3Int> GetTargetCells(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        List<Vector3Int> cells = new List<Vector3Int>();
        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetCell = GetOrStoreTarget(enemy, target, tilemap);

        switch (pattern)
        {
            case ProjectilePattern.Single:
                cells = GetSingleProjectilePath(enemyCell, targetCell, tilemap);
                break;

            case ProjectilePattern.EightDirection:
                cells = AoEShaper.GetEightDirectionalWave(enemyCell, range);
                break;

            case ProjectilePattern.Wave:
                cells = GetWavePattern(enemyCell, targetCell, tilemap);
                break;

            case ProjectilePattern.MultiLine:
                cells = GetMultiLinePattern(enemyCell, targetCell, tilemap);
                break;
        }

        return cells;
    }

    private List<Vector3Int> GetSingleProjectilePath(Vector3Int enemyCell, Vector3Int targetCell, Tilemap tilemap)
    {
        List<Vector3Int> path = GetLineOfCells(enemyCell, targetCell);
        if (path.Count > 0 && path[0] == enemyCell) path.RemoveAt(0);

        Vector3Int impactPoint = GetImpactPoint(enemyCell, targetCell, tilemap);
        List<Vector3Int> pathToImpact = new List<Vector3Int>();
        foreach (var cell in path)
        {
            pathToImpact.Add(cell);
            if (cell == impactPoint) break;
        }

        List<Vector3Int> cells = new List<Vector3Int>();
        if (projectileWidth > 1)
        {
            cells.AddRange(GetWideProjectileCells(pathToImpact, enemyCell, targetCell));
        }
        else
        {
            cells.AddRange(pathToImpact);
        }

        if (aoeRadius > 0)
        {
            cells.AddRange(GetAoECells(impactPoint, tilemap));
        }

        return cells;
    }

    private List<Vector3Int> GetWavePattern(Vector3Int enemyCell, Vector3Int targetCell, Tilemap tilemap)
    {
        List<Vector3Int> cells = new List<Vector3Int>();
        Vector3Int direction = GetCardinalDirection(enemyCell, targetCell);
        Vector3Int[] spreadOffsets = GetSpreadOffsets(direction, projectileCount);

        foreach (var offset in spreadOffsets)
        {
            Vector3Int startPos = enemyCell + offset;
            List<Vector3Int> line = AoEShaper.GetLineStraight(startPos, range, direction);
            cells.AddRange(line);
        }

        return cells;
    }

    private List<Vector3Int> GetMultiLinePattern(Vector3Int enemyCell, Vector3Int targetCell, Tilemap tilemap)
    {
        Vector3Int direction = GetCardinalDirection(enemyCell, targetCell);
        return AoEShaper.GetMultiLineWithGap(enemyCell, direction, range, lineCount, gapSize);
    }

    private Vector3Int[] GetSpreadOffsets(Vector3Int direction, int count)
    {
        Vector3Int perpendicular;
        if (direction.x != 0 && direction.y == 0) 
        {
            perpendicular = Vector3Int.up;
        }
        else if (direction.x == 0 && direction.y != 0) 
        {
            perpendicular = Vector3Int.right;
        }
        else // Diagonal
        {
            perpendicular = new Vector3Int(-direction.y, direction.x, 0);
        }

        List<Vector3Int> offsets = new List<Vector3Int>();
        int halfCount = count / 2;

        for (int i = 0; i < count; i++)
        {
            int offset = i - halfCount;
            offsets.Add(perpendicular * offset);
        }

        return offsets.ToArray();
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

    public override bool Execute(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        if (projectilePrefab == null || target == null) return false;

        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetCell = GetOrStoreTarget(enemy, target, tilemap);

        Vector3 throwDirection = tilemap.GetCellCenterWorld(targetCell) - enemy.transform.position;
        SpriteRenderer sr = enemy.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.flipX = throwDirection.x > 0;
        }

        Animator anim = enemy.GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetTrigger("use");
            var mono = enemy.GetComponent<MonoBehaviour>();
            if (mono != null)
            {
                mono.StartCoroutine(WaitForAnimationAndFire(anim, enemy, target, tilemap, controller));
                return true;
            }
        }

        Debug.LogWarning($"{enemy.name} missing MonoBehaviour for coroutine!");
        return false;
    }

    private IEnumerator WaitForAnimationAndFire(Animator anim, GameObject enemy, GameObject target, Tilemap tilemap, EnemyController controller)
    {
        while (anim.GetCurrentAnimatorStateInfo(0).normalizedTime < 1.0f || anim.IsInTransition(0))
        {
            yield return null;
        }

        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetCell = GetOrStoreTarget(enemy, target, tilemap);

        yield return enemy.GetComponent<MonoBehaviour>().StartCoroutine(
            SpawnProjectilesByPattern(enemy, target, tilemap, enemyCell, targetCell, controller)
        );

        yield return new WaitForSeconds(1.5f);
    }

    private IEnumerator SpawnProjectilesByPattern(GameObject enemy, GameObject target, Tilemap tilemap, Vector3Int enemyCell, Vector3Int targetCell, EnemyController controller)
    {
        yield return new WaitForSeconds(spawnDelay);

        if (enemy == null) yield break;

        switch (pattern)
        {
            case ProjectilePattern.Single:
                SpawnSingleProjectile(enemy, target, tilemap, enemyCell, targetCell, controller);
                break;

            case ProjectilePattern.EightDirection:
                yield return SpawnEightDirectionalProjectiles(enemy, target, tilemap, enemyCell, controller);
                break;

            case ProjectilePattern.Wave:
                yield return SpawnWaveProjectiles(enemy, target, tilemap, enemyCell, targetCell, controller);
                break;

            case ProjectilePattern.MultiLine:
                yield return SpawnMultiLineProjectiles(enemy, target, tilemap, enemyCell, targetCell, controller);
                break;
        }

        ClearStoredTarget(enemy);
    }

    private void SpawnSingleProjectile(GameObject enemy, GameObject target, Tilemap tilemap, Vector3Int enemyCell, Vector3Int targetCell, EnemyController controller)
    {
        Vector3Int impactCell = GetImpactPoint(enemyCell, targetCell, tilemap);
        Vector3 impactWorldPos = tilemap.GetCellCenterWorld(impactCell);

        GameObject projectile = Instantiate(projectilePrefab, controller.projOrigin.transform.position, Quaternion.identity);
        EnemyProjectileStraight projectileScript = projectile.GetComponent<EnemyProjectileStraight>();

        if (projectileScript != null)
        {
            float finalDamage = controller.enemyData.damage + damage;
            projectileScript.InitializeDirect(impactWorldPos, enemy, projectileSpeed, (hitPosition) =>
            {
                HandleProjectileHit(hitPosition, impactCell, tilemap, target, finalDamage);
            });
        }
    }

    private IEnumerator SpawnEightDirectionalProjectiles(GameObject enemy, GameObject target, Tilemap tilemap, Vector3Int enemyCell, EnemyController controller)
    {
        Vector3Int[] directions = {
            Vector3Int.right, Vector3Int.left,
            Vector3Int.up, Vector3Int.down,
            new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0),
            new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0)
        };

        foreach (var dir in directions)
        {
            Vector3Int targetPos = enemyCell + dir * range;
            Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetPos);

            GameObject projectile = Instantiate(projectilePrefab, controller.projOrigin.transform.position, Quaternion.identity);
            EnemyProjectileStraight projectileScript = projectile.GetComponent<EnemyProjectileStraight>();

            if (projectileScript != null)
            {
                float finalDamage = controller.enemyData.damage + damage;
                projectileScript.InitializeDirect(targetWorldPos, enemy, projectileSpeed, (hitPosition) =>
                {
                    HandleProjectileHit(hitPosition, targetPos, tilemap, target, finalDamage);
                });
            }

            if (staggerDelay > 0f)
                yield return new WaitForSeconds(staggerDelay);
        }
    }

    private IEnumerator SpawnWaveProjectiles(GameObject enemy, GameObject target, Tilemap tilemap, Vector3Int enemyCell, Vector3Int targetCell, EnemyController controller)
    {
        Vector3Int direction = GetCardinalDirection(enemyCell, targetCell);
        Vector3Int[] spreadOffsets = GetSpreadOffsets(direction, projectileCount);

        foreach (var offset in spreadOffsets)
        {
            Vector3Int startPos = enemyCell + offset;
            Vector3Int targetPos = startPos + direction * range;
            Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetPos);

            GameObject projectile = Instantiate(projectilePrefab, tilemap.GetCellCenterWorld(startPos), Quaternion.identity);
            EnemyProjectileStraight projectileScript = projectile.GetComponent<EnemyProjectileStraight>();

            if (projectileScript != null)
            {
                float finalDamage = controller.enemyData.damage + damage;
                projectileScript.InitializeDirect(targetWorldPos, enemy, projectileSpeed, (hitPosition) =>
                {
                    HandleProjectileHit(hitPosition, targetPos, tilemap, target, finalDamage);
                });
            }

            if (staggerDelay > 0f)
                yield return new WaitForSeconds(staggerDelay);
        }
    }

    private IEnumerator SpawnMultiLineProjectiles(GameObject enemy, GameObject target, Tilemap tilemap, Vector3Int enemyCell, Vector3Int targetCell, EnemyController controller)
    {
        Vector3Int direction = GetCardinalDirection(enemyCell, targetCell);
        List<Vector3Int> allCells = AoEShaper.GetMultiLineWithGap(enemyCell, direction, range, lineCount, gapSize);

        // Group by line for sequential spawning
        for (int i = 0; i < lineCount; i++)
        {
            int startIndex = i * (range + 1);
            for (int j = 0; j <= range && startIndex + j < allCells.Count; j++)
            {
                Vector3Int cell = allCells[startIndex + j];
                Vector3 worldPos = tilemap.GetCellCenterWorld(cell);

                GameObject projectile = Instantiate(projectilePrefab, worldPos, Quaternion.identity);
                EnemyProjectileStraight projectileScript = projectile.GetComponent<EnemyProjectileStraight>();

                if (projectileScript != null)
                {
                    float finalDamage = controller.enemyData.damage + damage;
                    Vector3Int targetPos = cell + direction * range;
                    Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetPos);

                    projectileScript.InitializeDirect(targetWorldPos, enemy, projectileSpeed, (hitPosition) =>
                    {
                        HandleProjectileHit(hitPosition, targetPos, tilemap, target, finalDamage);
                    });
                }
            }

            if (staggerDelay > 0f)
                yield return new WaitForSeconds(staggerDelay);
        }
    }

    private void HandleProjectileHit(Vector3 hitPosition, Vector3Int impactCell, Tilemap tilemap, GameObject target, float finalDamage)
    {
        if (target != null)
        {
            Vector3Int playerCell = tilemap.WorldToCell(target.transform.position);
            if (IsHit(playerCell, impactCell, projectileWidth))
            {
                var playerResources = target.GetComponent<PlayerResources>();
                if (playerResources != null)
                {
                    playerResources.DamagePlayer((int)finalDamage);
                    PlayerMovement.Instance?.InterruptMovementOnDamage();
                }
            }
        }

        if (aoeRadius > 0)
        {
            ApplyAoEDamage(impactCell, tilemap, finalDamage, target);
        }
    }

    private Vector3Int GetImpactPoint(Vector3Int from, Vector3Int to, Tilemap tilemap)
    {
        List<Vector3Int> path = GetLineOfCells(from, to);

        for (int i = 1; i < path.Count; i++)
        {
            Vector3Int cell = path[i];
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (canCollideWithObstacles && (tile == null || tile.tileData == null || !tile.tileData.isWalkable))
            {
                return path[i - 1];
            }

            if (canCollideWithSummonedWalls && tile != null && tile.hasSpawnedObj)
            {
                return path[i - 1];
            }
        }
        return to;
    }

    private List<Vector3Int> GetWideProjectileCells(List<Vector3Int> centerPath, Vector3Int from, Vector3Int to)
    {
        List<Vector3Int> allCells = new List<Vector3Int>();
        if (centerPath.Count == 0) return allCells;

        Vector2 direction = new Vector2(to.x - from.x, to.y - from.y).normalized;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);

        int offset = projectileWidth / 2;

        foreach (var cell in centerPath)
        {
            for (int i = -offset; i <= offset; i++)
            {
                Vector3Int wideCell = new Vector3Int(
                    cell.x + Mathf.RoundToInt(perpendicular.x * i),
                    cell.y + Mathf.RoundToInt(perpendicular.y * i),
                    0
                );

                if (!allCells.Contains(wideCell))
                    allCells.Add(wideCell);
            }
        }

        return allCells;
    }

    private List<Vector3Int> GetAoECells(Vector3Int center, Tilemap tilemap)
    {
        List<Vector3Int> cells = new List<Vector3Int>();

        for (int x = -aoeRadius; x <= aoeRadius; x++)
        {
            for (int y = -aoeRadius; y <= aoeRadius; y++)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) <= aoeRadius)
                {
                    Vector3Int cell = center + new Vector3Int(x, y, 0);
                    if (tilemap.HasTile(cell))
                    {
                        cells.Add(cell);
                    }
                }
            }
        }

        return cells;
    }

    private bool IsHit(Vector3Int playerCell, Vector3Int impactCell, int width)
    {
        if (width == 1)
        {
            return playerCell == impactCell;
        }

        int distance = Mathf.Max(Mathf.Abs(playerCell.x - impactCell.x), Mathf.Abs(playerCell.y - impactCell.y));
        return distance <= (width / 2);
    }

    private void ApplyAoEDamage(Vector3Int impactCell, Tilemap tilemap, float baseDamage, GameObject excludeTarget)
    {
        List<Vector3Int> aoeCells = GetAoECells(impactCell, tilemap);

        foreach (var cell in aoeCells)
        {
            Vector3 worldPos = tilemap.GetCellCenterWorld(cell);
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);

            foreach (var hit in hits)
            {
                if (hit.gameObject == excludeTarget) continue;

                var playerHealth = hit.GetComponent<Healthscript>();
                if (playerHealth != null)
                {
                    float aoeDamage = baseDamage * 0.5f;
                    playerHealth.TakeDamage((int)aoeDamage);
                }
            }
        }
    }

    public override void OnCooldownComplete(GameObject enemy)
    {
        Debug.Log($"{enemy.name}'s throw ability is ready!");
    }
}

public enum ProjectilePattern
{
    Single,          
    EightDirection,  
    Wave,           
    MultiLine       
}