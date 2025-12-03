using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "PatrolMovement", menuName = "Scriptable Objects/Enemy/Movement/Patrol")]
public class PatrolMovementPattern : MovementPatternSO
{
    [Header("Patrol Parameters")]
    [Range(1, 10)] public int patrolRadius = 3;
    [Range(0f, 1f)] public float targetDetectionRange = 5f;
    [Range(0f, 1f)] public float patrolSpeed = 0.5f;

    private Dictionary<GameObject, Vector3Int> lastKnownPositions = new Dictionary<GameObject, Vector3Int>();
    private Dictionary<GameObject, Vector3Int> patrolCenters = new Dictionary<GameObject, Vector3Int>();
    private Dictionary<GameObject, Vector3Int> currentPatrolTargets = new Dictionary<GameObject, Vector3Int>();

    public override Vector3Int CalculateTargetPosition(GameObject enemy, Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, SituationalContext context)
    {
        int distanceToTarget = Mathf.Max(Mathf.Abs(targetPos.x - currentPos.x), Mathf.Abs(targetPos.y - currentPos.y));

        // Target detected - pursue
        if (distanceToTarget <= targetDetectionRange)
        {
            lastKnownPositions[enemy] = targetPos;

            Vector3Int direction = new Vector3Int(
                targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
                targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
                0
            );

            Vector3Int nextPos = currentPos + direction;
            if (!IsFootprintValid(enemy, nextPos, tilemap))
                return Vector3Int.zero;

            return nextPos;
        }

        // No target - patrol
        if (!patrolCenters.ContainsKey(enemy))
            patrolCenters[enemy] = currentPos;

        if (!currentPatrolTargets.ContainsKey(enemy) || currentPatrolTargets[enemy] == currentPos)
            currentPatrolTargets[enemy] = GeneratePatrolTarget(patrolCenters[enemy], currentPos, tilemap);

        Vector3Int patrolTarget = currentPatrolTargets[enemy];
        Vector3Int patrolDir = new Vector3Int(
            patrolTarget.x > currentPos.x ? 1 : patrolTarget.x < currentPos.x ? -1 : 0,
            patrolTarget.y > currentPos.y ? 1 : patrolTarget.y < currentPos.y ? -1 : 0,
            0
        );

        // Skip movement sometimes based on patrol speed
        if (Random.Range(0f, 1f) > patrolSpeed)
            return currentPos;

        Vector3Int patrolNextPos = currentPos + patrolDir;
        if (!IsFootprintValid(enemy, patrolNextPos, tilemap))
            return Vector3Int.zero;

        return patrolNextPos;
    }

    private Vector3Int GeneratePatrolTarget(Vector3Int center, Vector3Int currentPos, Tilemap tilemap)
    {
        var validTargets = new List<Vector3Int>();

        for (int i = 0; i < 20; i++)
        {
            int randomX = center.x + Random.Range(-patrolRadius, patrolRadius + 1);
            int randomY = center.y + Random.Range(-patrolRadius, patrolRadius + 1);
            Vector3Int candidate = new Vector3Int(randomX, randomY, 0);

            if (tilemap.HasTile(candidate))
            {
                TileInstance tile = TileManager.Instance?.GetTileInstance(candidate);
                if (tile != null && tile.tileData != null && tile.tileData.isWalkable &&
                    !tile.hasCharacter && !tile.isReserved)
                {
                    validTargets.Add(candidate);
                }
            }
        }

        if (validTargets.Count > 0)
            return validTargets.OrderBy(pos => Vector3Int.Distance(currentPos, pos)).First();

        return currentPos;
    }

    public override bool ShouldAvoidHazards(SituationalContext context) => true;
    public override bool ShouldFlank(SituationalContext context) => false;
    public override bool ShouldRetreat(SituationalContext context) => false;
}