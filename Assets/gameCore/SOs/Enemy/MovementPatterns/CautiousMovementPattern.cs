using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "CautiousMovement", menuName = "Scriptable Objects/Enemy/Movement/Cautious")]
public class CautiousMovementPattern : MovementPatternSO
{
    [Header("Cautious Parameters")]
    [Range(0f, 1f)] public float hazardAvoidanceThreshold = 0.3f;
    [Range(1, 5)] public int safeDistanceFromTarget = 2;

    public override Vector3Int CalculateTargetPosition(GameObject enemy, Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, SituationalContext context)
    {
        if (context.safePosition != currentPos && context.safePosition != Vector3Int.zero)
        {
            Vector3Int direction = new Vector3Int(
                context.safePosition.x > currentPos.x ? 1 : context.safePosition.x < currentPos.x ? -1 : 0,
                context.safePosition.y > currentPos.y ? 1 : context.safePosition.y < currentPos.y ? -1 : 0,
                0
            );

            Vector3Int nextPos = currentPos + direction;

            if (Vector3Int.Distance(currentPos, nextPos) > maxMovementDistance)
                nextPos = currentPos + Vector3Int.RoundToInt(direction * maxMovementDistance);

            if (!IsFootprintValid(enemy, nextPos, tilemap))
                return Vector3Int.zero;

            return nextPos;
        }

        int distanceToTarget = Mathf.Max(Mathf.Abs(targetPos.x - currentPos.x), Mathf.Abs(targetPos.y - currentPos.y));

        if (distanceToTarget < safeDistanceFromTarget)
        {
            Vector3Int awayDirection = new Vector3Int(
                currentPos.x > targetPos.x ? 1 : currentPos.x < targetPos.x ? -1 : 0,
                currentPos.y > targetPos.y ? 1 : currentPos.y < targetPos.y ? -1 : 0,
                0
            );

            Vector3Int awayPos = currentPos + awayDirection;
            if (!IsFootprintValid(enemy, awayPos, tilemap))
                return Vector3Int.zero;

            return awayPos;
        }

        Vector3Int towardDirection = new Vector3Int(
            targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
            targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
            0
        );

        Vector3Int nextCautiousPos = currentPos + towardDirection;

        TileInstance nextTile = TileManager.Instance?.GetTileInstance(nextCautiousPos);
        if (nextTile != null && (nextTile.hasCharacter || nextTile.isReserved))
        {
            var alternatives = GetAlternativeDirections(towardDirection);
            foreach (var alt in alternatives)
            {
                Vector3Int altPos = currentPos + alt;
                if (IsFootprintValid(enemy, altPos, tilemap))
                {
                    TileInstance altTile = TileManager.Instance?.GetTileInstance(altPos);
                    if (altTile != null && !altTile.hasCharacter && !altTile.isReserved)
                        return altPos;
                }
            }
            return Vector3Int.zero;
        }

        if (!IsFootprintValid(enemy, nextCautiousPos, tilemap))
            return Vector3Int.zero;

        return nextCautiousPos;
    }

    private List<Vector3Int> GetAlternativeDirections(Vector3Int primaryDirection)
    {
        var alternatives = new List<Vector3Int>();

        if (primaryDirection.x != 0)
        {
            alternatives.Add(new Vector3Int(0, 1, 0));
            alternatives.Add(new Vector3Int(0, -1, 0));
        }
        else if (primaryDirection.y != 0)
        {
            alternatives.Add(new Vector3Int(1, 0, 0));
            alternatives.Add(new Vector3Int(-1, 0, 0));
        }
        alternatives.Add(new Vector3Int(1, 1, 0));
        alternatives.Add(new Vector3Int(-1, 1, 0));
        alternatives.Add(new Vector3Int(1, -1, 0));
        alternatives.Add(new Vector3Int(-1, -1, 0));

        return alternatives;
    }

    public override bool ShouldAvoidHazards(SituationalContext context) => context.dangerLevel > hazardAvoidanceThreshold;
    public override bool ShouldFlank(SituationalContext context) => false;
    public override bool ShouldRetreat(SituationalContext context) => context.healthPercentage < 0.5f || context.dangerLevel > 0.8f;
}