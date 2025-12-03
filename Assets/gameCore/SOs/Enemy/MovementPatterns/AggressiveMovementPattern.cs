using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "AggressiveMovement", menuName = "Scriptable Objects/Enemy/Movement/Aggressive")]
public class AggressiveMovementPattern : MovementPatternSO
{
    [Header("Aggressive Parameters")]
    [Range(0f, 1f)] public float obstacleTolerance = 0.8f;

    public override Vector3Int CalculateTargetPosition(
        GameObject enemy,
        Vector3Int currentPos,
        Vector3Int targetPos,
        Tilemap tilemap,
        SituationalContext context)
    {
        // Determine direction toward target (1 tile max)
        Vector3Int direction = new Vector3Int(
            targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
            targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
            0
        );

        Vector3Int nextPos = currentPos + direction;

        // One-step movement only (turn-based rule)
        if (!tilemap.HasTile(nextPos))
            return Vector3Int.zero;

        // Footprint-aware validation
        if (!IsFootprintValid(enemy, nextPos, tilemap))
            return Vector3Int.zero;

        return nextPos;
    }

    public override bool ShouldAvoidHazards(SituationalContext context)
    {
        return context.dangerLevel > (1f - obstacleTolerance);
    }

    public override bool ShouldFlank(SituationalContext context)
    {
        return false;
    }

    public override bool ShouldRetreat(SituationalContext context)
    {
        return context.healthPercentage < 0.1f;
    }
}
