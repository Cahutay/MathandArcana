using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "FlankingMovement", menuName = "Scriptable Objects/Enemy/Movement/Flanking")]
public class FlankingMovementPattern : MovementPatternSO
{
    [Header("Flanking Parameters")]
    [Range(1, 5)] public int preferredFlankingDistance = 2;
    [Range(0f, 1f)] public float flankingPreference = 0.7f;

    public override Vector3Int CalculateTargetPosition(GameObject enemy, Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, SituationalContext context)
    {
        // Use flanking opportunity if available
        if (context.isFlankingOpportunity && context.flankingPosition != Vector3Int.zero)
        {
            Vector3Int direction = new Vector3Int(
                context.flankingPosition.x > currentPos.x ? 1 : context.flankingPosition.x < currentPos.x ? -1 : 0,
                context.flankingPosition.y > currentPos.y ? 1 : context.flankingPosition.y < currentPos.y ? -1 : 0,
                0
            );

            Vector3Int nextPos = currentPos + direction;

            if (Vector3Int.Distance(currentPos, nextPos) > maxMovementDistance)
                nextPos = currentPos + Vector3Int.RoundToInt(direction * maxMovementDistance);

            if (!IsFootprintValid(enemy, nextPos, tilemap))
                return Vector3Int.zero;

            return nextPos;
        }

 
        Vector3Int directDirection = new Vector3Int(
            targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
            targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
            0
        );

        Vector3Int directPos = currentPos + directDirection;
        if (!IsFootprintValid(enemy, directPos, tilemap))
            return Vector3Int.zero;

        return directPos;
    }

    public override bool ShouldAvoidHazards(SituationalContext context) => context.dangerLevel > cautionLevel;
    public override bool ShouldFlank(SituationalContext context) => context.isFlankingOpportunity && Random.Range(0f, 1f) < flankingPreference;
    public override bool ShouldRetreat(SituationalContext context) => context.healthPercentage < 0.3f;
}