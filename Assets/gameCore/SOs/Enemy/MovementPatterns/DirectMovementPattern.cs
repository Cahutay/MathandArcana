using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "DirectMovement", menuName = "Scriptable Objects/Enemy/Movement/Direct")]
public class DirectMovementPattern : MovementPatternSO
{
    public override Vector3Int CalculateTargetPosition(
        GameObject enemy,
        Vector3Int currentPos,
        Vector3Int targetPos,
        Tilemap tilemap,
        SituationalContext context)
    {
        Debug.Log($"[DIRECT MOVEMENT] Current: {currentPos}, Target: {targetPos}");

        Vector3Int direction = new Vector3Int(
            targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
            targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
            0
        );

        Vector3Int nextPos = currentPos + direction;
        Debug.Log($"[DIRECT MOVEMENT] Calculated next position: {nextPos}, direction: {direction}");
        if (Vector3Int.Distance(currentPos, nextPos) > maxMovementDistance)
        {
            nextPos = currentPos + Vector3Int.RoundToInt(direction * maxMovementDistance);
            Debug.Log($"[DIRECT MOVEMENT] Clamped to max distance: {nextPos}");
        }
        if (!tilemap.HasTile(nextPos))
        {
            Debug.Log($"[DIRECT MOVEMENT] No tile at {nextPos}");
            return Vector3Int.zero;
        }

        // Footprint-aware validation
        if (!IsFootprintValid(enemy, nextPos, tilemap))
        {
            Debug.Log($"[DIRECT MOVEMENT] Footprint cannot fit at {nextPos}");
            return Vector3Int.zero;
        }

        Debug.Log($"[DIRECT MOVEMENT] Returning valid footprint-safe position: {nextPos}");
        return nextPos;
    }

    public override bool ShouldAvoidHazards(SituationalContext context)
    {
        return false;
    }

    public override bool ShouldFlank(SituationalContext context)
    {
        return false; // Direct movement no flank
    }

    public override bool ShouldRetreat(SituationalContext context)
    {
        return context.healthPercentage < 0.2f; // Retreat only at very low HP
    }
}
