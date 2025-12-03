using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "EvasiveMovement", menuName = "Scriptable Objects/Enemy/Movement/Evasive")]
public class EvasiveMovementPattern : MovementPatternSO
{
    [Header("Evasive Parameters")]
    [Range(0f, 1f)] public float lineOfSightAvoidance = 0.7f;
    [Range(1, 5)] public int preferredDistance = 3;

    public override Vector3Int CalculateTargetPosition(GameObject enemy, Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, SituationalContext context)
    {
        // Try to break line of sight
        if (context.hasLineOfSight && Random.Range(0f, 1f) < lineOfSightAvoidance)
        {
            var positions = GetPositionsThatBreakLineOfSight(currentPos, targetPos, tilemap);
            if (positions.Count > 0)
            {
                Vector3Int bestPos = positions.OrderBy(pos => Vector3Int.Distance(currentPos, pos)).First();
                Vector3Int direction = new Vector3Int(
                    bestPos.x > currentPos.x ? 1 : bestPos.x < currentPos.x ? -1 : 0,
                    bestPos.y > currentPos.y ? 1 : bestPos.y < currentPos.y ? -1 : 0,
                    0
                );

                Vector3Int nextPos = currentPos + direction;
                if (!IsFootprintValid(enemy, nextPos, tilemap))
                    return Vector3Int.zero;

                return nextPos;
            }
        }
        int currentDistance = Mathf.Max(Mathf.Abs(targetPos.x - currentPos.x), Mathf.Abs(targetPos.y - currentPos.y));

        if (currentDistance < preferredDistance)
        {
            // lapit, ew
            Vector3Int awayDir = new Vector3Int(
                currentPos.x > targetPos.x ? 1 : currentPos.x < targetPos.x ? -1 : 0,
                currentPos.y > targetPos.y ? 1 : currentPos.y < targetPos.y ? -1 : 0,
                0
            );

            Vector3Int awayPos = currentPos + awayDir;
            if (!IsFootprintValid(enemy, awayPos, tilemap))
                return Vector3Int.zero;

            return awayPos;
        }
        else if (currentDistance > preferredDistance + 1)
        {
            // layo, lumapit
            Vector3Int towardDir = new Vector3Int(
                targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
                targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
                0
            );

            Vector3Int towardPos = currentPos + towardDir;
            if (!IsFootprintValid(enemy, towardPos, tilemap))
                return Vector3Int.zero;

            return towardPos;
        }

        // At preferred 
        return currentPos;
    }

    private List<Vector3Int> GetPositionsThatBreakLineOfSight(Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap)
    {
        var validPositions = new List<Vector3Int>();
        var neighbors = GetNeighbors(currentPos, tilemap);

        foreach (var neighbor in neighbors)
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(neighbor);
            if (tile != null && tile.tileData != null && tile.tileData.isWalkable &&
                !tile.hasCharacter && !tile.isReserved)
            {
                if (!HasLineOfSight(neighbor, targetPos, tilemap))
                    validPositions.Add(neighbor);
            }
        }

        return validPositions;
    }

    private bool HasLineOfSight(Vector3Int from, Vector3Int to, Tilemap tilemap)
    {
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);

        if (dx <= 1 && dy <= 1) return true;

        Vector3Int direction = new Vector3Int(
            to.x > from.x ? 1 : to.x < from.x ? -1 : 0,
            to.y > from.y ? 1 : to.y < from.y ? -1 : 0,
            0
        );

        Vector3Int current = from + direction;
        while (current != to)
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(current);
            if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                return false;
            current += direction;
        }

        return true;
    }

    private List<Vector3Int> GetNeighbors(Vector3Int cell, Tilemap tilemap)
    {
        var offsets = new Vector3Int[]
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down,
            new Vector3Int(1, 1, 0), new Vector3Int(-1, 1, 0),
            new Vector3Int(1, -1, 0), new Vector3Int(-1, -1, 0)
        };

        var neighbors = new List<Vector3Int>();
        foreach (var offset in offsets)
        {
            Vector3Int neighbor = cell + offset;
            if (tilemap.HasTile(neighbor))
                neighbors.Add(neighbor);
        }

        return neighbors;
    }

    public override bool ShouldAvoidHazards(SituationalContext context) => true;
    public override bool ShouldFlank(SituationalContext context) => false;
    public override bool ShouldRetreat(SituationalContext context) => context.healthPercentage < 0.4f;
}