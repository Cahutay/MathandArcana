using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "JumpAbility", menuName = "Scriptable Objects/Enemy/Abilities/Jump")]
public class useJump : EnemyAbilitySO
{
    [Header("Jump Parameters")]
    [Range(1, 10)] public int jumpDistance = 5;
    [Range(1f, 5f)] public float jumpDamage = 2f;
    [Range(0f, 1f)] public float adjacentDamageMultiplier = 0.5f;

    [Header("Knockback")]
    [Range(1, 3)] public int knockbackDistance = 1;

    [Header("Animation")]
    [Range(0.3f, 2f)] public float jumpDuration = 0.8f;
    [Range(0.5f, 3f)] public float jumpHeight = 2f;

    [Header("Visual Effects")]
    public GameObject landingEffectPrefab;
    public float landingEffectDuration = 1f;

    public override bool CanUse(GameObject enemy, GameObject target, Tilemap tilemap, SituationalContext context)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        Vector3Int currentPos = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetPos = tilemap.WorldToCell(target.transform.position);

        int distance = Mathf.Max(Mathf.Abs(targetPos.x - currentPos.x), Mathf.Abs(targetPos.y - currentPos.y));

        if (distance > range || distance <= 1)
        {
            Debug.Log($"[JUMP] Cannot use - distance {distance} not in range [2, {range}]");
            return false;
        }

        if (!CanLandOn(targetPos, tilemap, controller.enemyData.footprint))
        {
            Debug.Log($"[JUMP] Cannot use - cannot land on {targetPos}");
            return false;
        }
        if (context.healthPercentage < healthThreshold)
        {
            Debug.Log($"[JUMP] Cannot use - health {context.healthPercentage:F2} below threshold {healthThreshold}");
            return false;
        }

        return true;
    }

    public override List<Vector3Int> GetTargetCells(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        List<Vector3Int> cells = new List<Vector3Int>();

        Vector3Int currentPos = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetPos = GetOrStoreTarget(enemy, target, tilemap);
        cells.Add(targetPos);
        Vector3Int direction = GetJumpDirection(currentPos, targetPos);

        List<Vector3Int> adjacentTiles = GetAdjacentDamageTiles(targetPos, direction);
        cells.AddRange(adjacentTiles);

        return cells;
    }

    public override bool Execute(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        Vector3Int currentPos = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetPos = GetOrStoreTarget(enemy, target, tilemap);

        Vector3Int direction = GetJumpDirection(currentPos, targetPos);

        var mono = enemy.GetComponent<MonoBehaviour>();
        if (mono != null)
        {
            mono.StartCoroutine(ExecuteJumpSequence(enemy, target, tilemap, controller, currentPos, targetPos, direction));
            return true;
        }

        Debug.LogWarning($"{enemy.name} missing MonoBehaviour for jump coroutine!");
        return false;
    }

    private IEnumerator ExecuteJumpSequence(GameObject enemy, GameObject target, Tilemap tilemap,
        EnemyController controller, Vector3Int fromPos, Vector3Int toPos, Vector3Int direction)
    {
        foreach (var cell in controller.enemyData.footprint.getprints(fromPos))
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = false;
                tile.isReserved = false;
            }
        }
        foreach (var cell in controller.enemyData.footprint.getprints(toPos))
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile != null)
            {
                tile.isReserved = true;
            }
        }

        
        Animator anim = enemy.GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetTrigger("jump");
        }

     
        Vector3 startPos = enemy.transform.position;
        Vector3 endPos = tilemap.GetCellCenterWorld(toPos);
        float elapsed = 0f;

        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / jumpDuration;

            Vector3 currentPos = Vector3.Lerp(startPos, endPos, t);
            float heightOffset = jumpHeight * Mathf.Sin(t * Mathf.PI);
            currentPos.y += heightOffset;

            enemy.transform.position = currentPos;
            yield return null;
        }

        enemy.transform.position = endPos;

      
        foreach (var cell in controller.enemyData.footprint.getprints(toPos))
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = true;
                tile.isReserved = false;
            }
        }

     
        if (landingEffectPrefab != null)
        {
            GameObject effect = Object.Instantiate(landingEffectPrefab, endPos, Quaternion.identity);
            Object.Destroy(effect, landingEffectDuration);
        }

       
        ApplyJumpDamage(toPos, direction, tilemap, controller, target, fromPos);

       
        ClearStoredTarget(enemy);
    }

    private void ApplyJumpDamage(Vector3Int landingPos, Vector3Int direction, Tilemap tilemap,
        EnemyController controller, GameObject target, Vector3Int enemyOriginalPos)
    {
        float fullDamage = controller.enemyData.damage + jumpDamage;
        float adjacentDamage = fullDamage * adjacentDamageMultiplier;

        Vector3 landingWorldPos = tilemap.GetCellCenterWorld(landingPos);
        Collider2D[] hits = Physics2D.OverlapPointAll(landingWorldPos);

        foreach (var hit in hits)
        {
            var playerResources = hit.GetComponent<PlayerResources>();
            if (playerResources != null)
            {
                playerResources.DamagePlayer((int)fullDamage);
                PlayerMovement.Instance?.InterruptMovementOnDamage();
                Debug.Log($"{controller.gameObject.name} jumped and dealt {fullDamage} damage to player!");
                if (KnockbackManager.Instance != null)
                {
                    KnockbackManager.Instance.ApplyKnockback(
                        hit.gameObject,
                        enemyOriginalPos,
                        knockbackDistance,
                        tilemap
                    );
                }

                break;
            }
        }
        List<Vector3Int> adjacentTiles = GetAdjacentDamageTiles(landingPos, direction);
        foreach (var adjacentCell in adjacentTiles)
        {
            Vector3 adjacentWorldPos = tilemap.GetCellCenterWorld(adjacentCell);
            Collider2D[] adjacentHits = Physics2D.OverlapPointAll(adjacentWorldPos);

            foreach (var hit in adjacentHits)
            {
                var playerResources = hit.GetComponent<PlayerResources>();
                if (playerResources != null)
                {
                    playerResources.DamagePlayer((int)adjacentDamage);
                    Debug.Log($"{controller.gameObject.name} dealt {adjacentDamage} splash damage at {adjacentCell}!");
                    continue;
                }

                var healthScript = hit.GetComponent<Healthscript>();
                if (healthScript != null)
                {
                    healthScript.TakeDamage((int)adjacentDamage);
                    Debug.Log($"{controller.gameObject.name} dealt {adjacentDamage} splash damage to {hit.gameObject.name}");
                }
            }
        }
    }

    private Vector3Int GetJumpDirection(Vector3Int from, Vector3Int to)
    {
        // Normalize direction to -1, 0, or 1 for each axis
        int dx = to.x > from.x ? 1 : to.x < from.x ? -1 : 0;
        int dy = to.y > from.y ? 1 : to.y < from.y ? -1 : 0;
        return new Vector3Int(dx, dy, 0);
    }

    private List<Vector3Int> GetAdjacentDamageTiles(Vector3Int center, Vector3Int direction)
    {
        List<Vector3Int> tiles = new List<Vector3Int>();

        // Determine if jump is diagonal or straight
        bool isDiagonal = direction.x != 0 && direction.y != 0;

        if (isDiagonal)
        {
            tiles.Add(center + new Vector3Int(1, 1, 0));    // NE
            tiles.Add(center + new Vector3Int(1, -1, 0));   // SE
            tiles.Add(center + new Vector3Int(-1, 1, 0));   // NW
            tiles.Add(center + new Vector3Int(-1, -1, 0));  // SW
        }
        else
        {
            if (direction.x != 0) // Horizontal jump
            {
                tiles.Add(center + new Vector3Int(0, 1, 0));  // North
                tiles.Add(center + new Vector3Int(0, -1, 0)); // South
            }
            else if (direction.y != 0) // Vertical jump
            {
                tiles.Add(center + new Vector3Int(1, 0, 0));  // East
                tiles.Add(center + new Vector3Int(-1, 0, 0)); // West
            }
        }

        return tiles;
    }

    private bool CanLandOn(Vector3Int position, Tilemap tilemap, footsprint footprint)
    {
        foreach (var cell in footprint.getprints(position))
        {
            if (!tilemap.HasTile(cell))
                return false;

            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                return false;
        }
        return true;
    }

    public override void OnCooldownComplete(GameObject enemy)
    {
        Debug.Log($"{enemy.name}'s jump ability is ready!");
    }
}