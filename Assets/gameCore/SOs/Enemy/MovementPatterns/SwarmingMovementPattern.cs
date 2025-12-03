using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "SwarmingMovement", menuName = "Scriptable Objects/Enemy/Movement/Swarming")]
public class SwarmingMovementPattern : MovementPatternSO
{
    [Header("Swarming Parameters")]
    [Range(1, 5)] public int swarmRadius = 2;
    [Range(0f, 1f)] public float swarmCohesion = 0.6f;
    [Range(0f, 1f)] public float targetAttraction = 0.4f;

    public override Vector3Int CalculateTargetPosition(GameObject enemy, Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, SituationalContext context)
    {
        var nearbyEnemies = FindNearbyEnemies(currentPos, swarmRadius);

        if (nearbyEnemies.Count > 0)
        {
            Vector3Int swarmCenter = CalculateSwarmCenter(nearbyEnemies);

            Vector3Int swarmDirection = new Vector3Int(
                swarmCenter.x > currentPos.x ? 1 : swarmCenter.x < currentPos.x ? -1 : 0,
                swarmCenter.y > currentPos.y ? 1 : swarmCenter.y < currentPos.y ? -1 : 0,
                0
            );

            Vector3Int targetDirection = new Vector3Int(
                targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
                targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
                0
            );

            Vector3Int finalDirection = BlendDirections(swarmDirection, targetDirection, swarmCohesion, targetAttraction);
            Vector3Int nextPos = currentPos + finalDirection;

            if (Vector3Int.Distance(currentPos, nextPos) > maxMovementDistance)
                nextPos = currentPos + Vector3Int.RoundToInt(finalDirection * maxMovementDistance);

            if (!IsFootprintValid(enemy, nextPos, tilemap))
                return Vector3Int.zero;

            return nextPos;
        }

        Vector3Int direction = new Vector3Int(
            targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
            targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
            0
        );

        Vector3Int soloNextPos = currentPos + direction;
        if (!IsFootprintValid(enemy, soloNextPos, tilemap))
            return Vector3Int.zero;

        return soloNextPos;
    }

    private List<Vector3Int> FindNearbyEnemies(Vector3Int currentPos, int radius)
    {
        var nearbyEnemies = new List<Vector3Int>();
        var allEnemies = TurnManager.Instance?.GetAllEnemies();
        if (allEnemies == null) return nearbyEnemies;

        foreach (var e in allEnemies)
        {
            if (e == null) continue;

            Vector3Int enemyPos = TileManager.Instance?.MainTilemap.WorldToCell(e.transform.position) ?? Vector3Int.zero;
            int distance = Mathf.Max(Mathf.Abs(enemyPos.x - currentPos.x), Mathf.Abs(enemyPos.y - currentPos.y));

            if (distance <= radius && distance > 0)
                nearbyEnemies.Add(enemyPos);
        }

        return nearbyEnemies;
    }

    private Vector3Int CalculateSwarmCenter(List<Vector3Int> enemyPositions)
    {
        if (enemyPositions.Count == 0) return Vector3Int.zero;

        int avgX = Mathf.RoundToInt((float)enemyPositions.Average(pos => pos.x));
        int avgY = Mathf.RoundToInt((float)enemyPositions.Average(pos => pos.y));

        return new Vector3Int(avgX, avgY, 0);
    }

    private Vector3Int BlendDirections(Vector3Int swarmDir, Vector3Int targetDir, float swarmWeight, float targetWeight)
    {
        float totalWeight = swarmWeight + targetWeight;
        if (totalWeight == 0) return Vector3Int.zero;

        float swarmRatio = swarmWeight / totalWeight;
        float targetRatio = targetWeight / totalWeight;

        int finalX = Mathf.Clamp(Mathf.RoundToInt(swarmDir.x * swarmRatio + targetDir.x * targetRatio), -1, 1);
        int finalY = Mathf.Clamp(Mathf.RoundToInt(swarmDir.y * swarmRatio + targetDir.y * targetRatio), -1, 1);

        return new Vector3Int(finalX, finalY, 0);
    }

    public override bool ShouldAvoidHazards(SituationalContext context) => context.dangerLevel > 0.5f;
    public override bool ShouldFlank(SituationalContext context) => false;
    public override bool ShouldRetreat(SituationalContext context) => context.healthPercentage < 0.3f;
}