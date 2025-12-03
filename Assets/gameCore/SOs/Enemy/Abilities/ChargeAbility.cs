using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "ChargeAbility", menuName = "Scriptable Objects/Enemy/Abilities/Charge")]
public class ChargeAbility : EnemyAbilitySO
{
    [Header("Charge Parameters")]
    [Range(1, 10)] public int chargeDistance = 5;
    [Range(1f, 3f)] public float abilityDamage = 3f;
    public bool chargeThroughObstacles = false;

    public override bool CanUse(GameObject enemy, GameObject target, Tilemap tilemap, SituationalContext context)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        Vector3Int currentPos = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetPos = tilemap.WorldToCell(target.transform.position);

        int distanceToTarget = GetDistanceFromEdge(currentPos, targetPos, controller.enemyData.footprint);

        int minChargeDistance = Mathf.Max(3, chargeDistance / 2);

        if (distanceToTarget > range || distanceToTarget < minChargeDistance)
        {
            Debug.Log($"[CHARGE] Cannot use - distance {distanceToTarget} not in range [{minChargeDistance}, {range}]");
            return false;
        }

        if (!chargeThroughObstacles && !HasClearPath(currentPos, targetPos, tilemap, controller.enemyData.footprint))
        {
            Debug.Log($"[CHARGE] Cannot use - no clear path");
            return false;
        }

        if (context.healthPercentage < healthThreshold)
        {
            Debug.Log($"[CHARGE] Cannot use - health {context.healthPercentage:F2} below threshold {healthThreshold}");
            return false;
        }

        return true;
    }

    private int GetDistanceFromEdge(Vector3Int origin, Vector3Int target, footsprint footprint)
    {
        var footprintCells = footprint.getprints(origin);

        int minDistance = int.MaxValue;
        foreach (var cell in footprintCells)
        {
            int dist = Mathf.Max(Mathf.Abs(target.x - cell.x), Mathf.Abs(target.y - cell.y));
            if (dist < minDistance)
                minDistance = dist;
        }

        return minDistance;
    }

    public override List<Vector3Int> GetTargetCells(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        List<Vector3Int> cells = new List<Vector3Int>();

        Vector3Int currentPos = tilemap.WorldToCell(enemy.transform.position);
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return cells;

        // Use stored target position for telegraph
        Vector3Int targetPos = GetOrStoreTarget(enemy, target, tilemap);

        Vector3Int direction = new Vector3Int(
            targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
            targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
            0
        );

        Vector3Int targetAdjacent = targetPos - direction;
        List<Vector3Int> chargePath = CalculateChargePath(currentPos, targetAdjacent, tilemap, controller.enemyData.footprint);

        cells.AddRange(chargePath);

        return cells;
    }

    public override bool Execute(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        Vector3Int currentPos = tilemap.WorldToCell(enemy.transform.position);

        // Use stored target position
        Vector3Int storedTargetPos = GetOrStoreTarget(enemy, target, tilemap);

        Vector3Int direction = new Vector3Int(
            storedTargetPos.x > currentPos.x ? 1 : storedTargetPos.x < currentPos.x ? -1 : 0,
            storedTargetPos.y > currentPos.y ? 1 : storedTargetPos.y < currentPos.y ? -1 : 0,
            0
        );

        SpriteRenderer sr = enemy.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (direction.x > 0)
                sr.flipX = true;
            else if (direction.x < 0)
                sr.flipX = false;
        }

        Vector3Int targetAdjacent = storedTargetPos - direction;

        // Clear current footprint
        foreach (var cell in controller.enemyData.footprint.getprints(currentPos))
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = false;
                tile.isReserved = false;
            }
        }

        List<Vector3Int> chargePath = CalculateChargePath(currentPos, targetAdjacent, tilemap, controller.enemyData.footprint);
        Vector3Int finalPosition = currentPos;
        GameObject hitTarget = null;

        // NEW: Check each step for characters during execution
        foreach (var step in chargePath)
        {
            // Check if we can move to this position
            if (CanMoveTo(step, tilemap, controller.enemyData.footprint, currentPos))
            {
                // NEW: Check for characters at this position BEFORE moving
                GameObject characterAtPosition = GetCharacterAtPosition(step, controller.enemyData.footprint, enemy);

                if (characterAtPosition != null)
                {
                    // Found a character! Stop charging here
                    Debug.Log($"{enemy.name} charge collision with {characterAtPosition.name} at {step}!");
                    hitTarget = characterAtPosition;
                    // Don't update finalPosition - stay at previous position
                    break;
                }

                // No character found, continue charging
                finalPosition = step;
                Debug.Log($"{enemy.name} charges to {finalPosition}");
            }
            else if (!chargeThroughObstacles)
            {
                Debug.Log($"{enemy.name} charge blocked at {step}");
                break;
            }
        }

        // Move to final position
        Vector3 worldPos = tilemap.GetCellCenterWorld(finalPosition);
        enemy.transform.position = worldPos;

        var anim = enemy.GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetTrigger("charge");
        }

        // Mark new footprint
        foreach (var cell in controller.enemyData.footprint.getprints(finalPosition))
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = true;
                tile.isReserved = false;
            }
        }

        // NEW: Apply damage to hit target if we collided with something
        if (hitTarget != null)
        {
            // Try to damage player
            var playerHealth = hitTarget.GetComponent<Healthscript>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage((int)abilityDamage);
                Debug.Log($"{enemy.name} charged and dealt {abilityDamage} damage to player!");
            }
            else
            {
                // Try to damage enemy
                var enemyHealth = hitTarget.GetComponent<EnemyController>();
                if (enemyHealth != null)
                {
                    enemyHealth.TakeDamage(abilityDamage);
                    Debug.Log($"{enemy.name} charged and dealt {abilityDamage} damage to {hitTarget.name}!");
                }
            }
        }
        else
        {
            // No collision during charge
            Debug.Log($"{enemy.name} charged to {finalPosition} but hit nothing");
        }

        // Clear stored target after execution
        ClearStoredTarget(enemy);

        return true;
    }

    /// <summary>
    /// NEW METHOD: Checks if there's a character (player or enemy) occupying the given position
    /// </summary>
    private GameObject GetCharacterAtPosition(Vector3Int position, footsprint footprint, GameObject ignoreSelf)
    {
        foreach (var cell in footprint.getprints(position))
        {
            Vector3 worldPos = TileManager.Instance.MainTilemap.GetCellCenterWorld(cell);

            // Check for player
            Collider2D playerCollider = Physics2D.OverlapPoint(worldPos, LayerMask.GetMask("Player"));
            if (playerCollider != null)
            {
                return playerCollider.gameObject;
            }

            // Check for enemies (but ignore self)
            Collider2D enemyCollider = Physics2D.OverlapPoint(worldPos, LayerMask.GetMask("Enemy"));
            if (enemyCollider != null && enemyCollider.gameObject != ignoreSelf)
            {
                return enemyCollider.gameObject;
            }
        }

        return null;
    }

    private List<Vector3Int> CalculateChargePath(Vector3Int start, Vector3Int end, Tilemap tilemap, footsprint footprint)
    {
        var path = new List<Vector3Int>();
        Vector3Int current = start;

        Vector3Int direction = new Vector3Int(
            end.x > start.x ? 1 : end.x < start.x ? -1 : 0,
            end.y > start.y ? 1 : end.y < start.y ? -1 : 0,
            0
        );

        while (current != end && path.Count < chargeDistance)
        {
            current += direction;

            bool canFit = true;
            foreach (var cell in footprint.getprints(current))
            {
                if (!tilemap.HasTile(cell))
                {
                    canFit = false;
                    break;
                }

                TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
                if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                {
                    if (!chargeThroughObstacles)
                    {
                        canFit = false;
                        break;
                    }
                }
            }

            if (!canFit)
            {
                Debug.Log($"[CHARGE PATH] Stopped at {current} - footprint can't fit");
                break;
            }

            path.Add(current);
        }

        return path;
    }

    private bool HasClearPath(Vector3Int start, Vector3Int end, Tilemap tilemap, footsprint footprint)
    {
        Vector3Int direction = new Vector3Int(
            end.x > start.x ? 1 : end.x < start.x ? -1 : 0,
            end.y > start.y ? 1 : end.y < start.y ? -1 : 0,
            0
        );

        Vector3Int current = start + direction;
        while (current != end)
        {
            foreach (var cell in footprint.getprints(current))
            {
                TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
                if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                    return false;

                if (tile.hasCharacter || tile.isReserved)
                    return false;
            }

            current += direction;
        }

        return true;
    }

    private bool CanMoveTo(Vector3Int position, Tilemap tilemap, footsprint footprint, Vector3Int ignoreOrigin)
    {
        foreach (var cell in footprint.getprints(position))
        {
            if (!tilemap.HasTile(cell))
                return false;

            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                return chargeThroughObstacles;

            bool isCurrentPosition = footprint.getprints(ignoreOrigin).Contains(cell);
            if (!isCurrentPosition && (tile.hasCharacter || tile.isReserved))
                return chargeThroughObstacles;
        }

        return true;
    }

    public override void OnCooldownComplete(GameObject enemy)
    {
        Debug.Log($"{enemy.name}'s charge ability is ready!");
    }
}