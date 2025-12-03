using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;

public static class SituationalAwareness
{
    public static SituationalContext AnalyzeSituation(GameObject enemy, GameObject target, Tilemap tilemap, EnemyBehaviorSO behavior)
    {
        var context = new SituationalContext();
        var controller = enemy.GetComponent<EnemyController>();
        
        if (controller == null) return context;
        
        // Health assessment
        context.healthPercentage = controller.instance.currentHealth / controller.instance.data.Mhealth;
        
        // Position analysis
        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetCell = tilemap.WorldToCell(target.transform.position);
        
        // Danger assessment
        context.dangerLevel = AssessDangerLevel(enemyCell, tilemap);
        
        // Line of sight check
        context.hasLineOfSight = HasLineOfSight(enemyCell, targetCell, tilemap);
        
        // Flanking opportunity
        context.isFlankingOpportunity = CheckFlankingOpportunity(enemyCell, targetCell, tilemap, behavior.maxFlankingDistance);
        if (context.isFlankingOpportunity)
        {
            context.flankingPosition = FindFlankingPosition(enemyCell, targetCell, tilemap);
        }
        
        // Crowding check
        context.isCrowded = CheckCrowding(enemyCell, tilemap);
        
        // Safe position finding
        context.safePosition = FindSafePosition(enemyCell, targetCell, tilemap, context.dangerLevel);
        
        // Hazard and blockage detection
        context.hazardTiles = DetectHazardTiles(enemyCell, targetCell, tilemap);
        context.blockedTiles = DetectBlockedTiles(enemyCell, targetCell, tilemap);
        
        return context;
    }
    
    private static float AssessDangerLevel(Vector3Int position, Tilemap tilemap)
    {
        float danger = 0f;
        
        // Check surrounding tiles for hazards
        var neighbors = GetNeighbors(position, tilemap);
        foreach (var neighbor in neighbors)
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(neighbor);
            if (tile != null)
            {
                // Add danger for occupied tiles (potential threats)
                if (tile.hasCharacter) danger += 0.3f;
                
                // Add danger for reserved tiles (enemy movement)
                if (tile.isReserved) danger += 0.2f;
                
                // Add danger for hazard tiles (if you implement them)
                if (tile.tileData != null && !tile.tileData.isWalkable) danger += 0.4f;
            }
        }
        
        return Mathf.Clamp01(danger);
    }
    
    private static bool HasLineOfSight(Vector3Int from, Vector3Int to, Tilemap tilemap)
    {
        // Simple line of sight check - can be enhanced with raycasting
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);
        
        // Direct line (no obstacles in between)
        if (dx <= 1 && dy <= 1) return true;
        
        // Check if path is clear (simplified)
        Vector3Int direction = new Vector3Int(
            to.x > from.x ? 1 : to.x < from.x ? -1 : 0,
            to.y > from.y ? 1 : to.y < from.y ? -1 : 0,
            0
        );
        
        // Safety check: if direction is zero, positions are the same or calculation failed
        if (direction == Vector3Int.zero) return true;
        
        // Calculate maximum distance to prevent infinite loops
        int maxDistance = Mathf.Max(dx, dy);
        int iterations = 0;
        
        Vector3Int current = from + direction;
        while (current != to && iterations < maxDistance + 10) // Add buffer for safety
        {
            iterations++;
            TileInstance tile = TileManager.Instance?.GetTileInstance(current);
            if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                return false;
            current += direction;
        }
        
        // If we exceeded max iterations, something went wrong - return false for safety
        if (iterations >= maxDistance + 10)
        {
            Debug.LogWarning($"HasLineOfSight: Exceeded max iterations from {from} to {to}");
            return false;
        }
        
        return true;
    }
    
    private static bool CheckFlankingOpportunity(Vector3Int enemyPos, Vector3Int targetPos, Tilemap tilemap, int maxDistance)
    {
        int distance = Mathf.Max(Mathf.Abs(enemyPos.x - targetPos.x), Mathf.Abs(enemyPos.y - targetPos.y));
        return distance <= maxDistance && distance > 1;
    }
    
    private static Vector3Int FindFlankingPosition(Vector3Int enemyPos, Vector3Int targetPos, Tilemap tilemap)
    {
        // Find a position that's behind or to the side of the target (not directly in front)
        var candidates = new List<Vector3Int>();
        
        // Calculate direction from target to enemy to determine "front"
        Vector3Int frontDirection = new Vector3Int(
            enemyPos.x > targetPos.x ? 1 : enemyPos.x < targetPos.x ? -1 : 0,
            enemyPos.y > targetPos.y ? 1 : enemyPos.y < targetPos.y ? -1 : 0,
            0
        );
        
        // Check positions around the target (2-3 tiles away for flanking)
        for (int x = -3; x <= 3; x++)
        {
            for (int y = -3; y <= 3; y++)
            {
                Vector3Int candidate = targetPos + new Vector3Int(x, y, 0);
                if (candidate == targetPos) continue;
                
                // Prefer positions that are NOT in the front direction (side/behind)
                Vector3Int candidateDirection = new Vector3Int(
                    candidate.x > targetPos.x ? 1 : candidate.x < targetPos.x ? -1 : 0,
                    candidate.y > targetPos.y ? 1 : candidate.y < targetPos.y ? -1 : 0,
                    0
                );
                
                // Skip if directly in front of target (same direction as enemy)
                if (candidateDirection == frontDirection) continue;
                
                TileInstance tile = TileManager.Instance?.GetTileInstance(candidate);
                if (tile != null && tile.tileData != null && tile.tileData.isWalkable && 
                    !tile.hasCharacter && !tile.isReserved)
                {
                    // Prioritize positions that are closer to the enemy and provide good flanking angle
                    int distanceFromEnemy = Mathf.Max(Mathf.Abs(candidate.x - enemyPos.x), Mathf.Abs(candidate.y - enemyPos.y));
                    int distanceFromTarget = Mathf.Max(Mathf.Abs(candidate.x - targetPos.x), Mathf.Abs(candidate.y - targetPos.y));
                    
                    // Good flanking position: 1-3 tiles from target, reachable from enemy
                    if (distanceFromTarget >= 1 && distanceFromTarget <= 3)
                    {
                        candidates.Add(candidate);
                    }
                }
            }
        }
        
        // Return the closest valid position to the enemy (makes it easier to reach)
        if (candidates.Count > 0)
        {
            return candidates.OrderBy(pos => 
            {
                int dist = Mathf.Max(Mathf.Abs(pos.x - enemyPos.x), Mathf.Abs(pos.y - enemyPos.y));
                return dist;
            }).FirstOrDefault();
        }
        
        return Vector3Int.zero;
    }
    
    private static bool CheckCrowding(Vector3Int position, Tilemap tilemap)
    {
        var neighbors = GetNeighbors(position, tilemap);
        int occupiedNeighbors = 0;
        
        foreach (var neighbor in neighbors)
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(neighbor);
            if (tile != null && tile.hasCharacter)
                occupiedNeighbors++;
        }
        
        return occupiedNeighbors >= 3; // Consider crowded if 3+ neighbors occupied
    }
    
    private static Vector3Int FindSafePosition(Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, float dangerLevel)
    {
        // Find a position with lower danger level
        var candidates = GetNeighbors(currentPos, tilemap);
        Vector3Int safest = currentPos;
        float lowestDanger = dangerLevel;
        
        foreach (var candidate in candidates)
        {
            float candidateDanger = AssessDangerLevel(candidate, tilemap);
            if (candidateDanger < lowestDanger)
            {
                lowestDanger = candidateDanger;
                safest = candidate;
            }
        }
        
        return safest;
    }
    
    private static List<Vector3Int> DetectHazardTiles(Vector3Int from, Vector3Int to, Tilemap tilemap)
    {
        var hazards = new List<Vector3Int>();
        
        // If positions are the same, return empty list
        if (from == to) return hazards;
        
        // Check path for hazard tiles (you can expand this based on your hazard system)
        Vector3Int direction = new Vector3Int(
            to.x > from.x ? 1 : to.x < from.x ? -1 : 0,
            to.y > from.y ? 1 : to.y < from.y ? -1 : 0,
            0
        );
        
        // Safety check: if direction is zero, positions are the same or calculation failed
        if (direction == Vector3Int.zero) return hazards;
        
        // Calculate maximum distance to prevent infinite loops
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);
        int maxDistance = Mathf.Max(dx, dy);
        int iterations = 0;
        
        Vector3Int current = from;
        while (current != to && iterations < maxDistance + 10) // Add buffer for safety
        {
            iterations++;
            TileInstance tile = TileManager.Instance?.GetTileInstance(current);
            if (tile != null && tile.tileData != null && !tile.tileData.isWalkable)
            {
                hazards.Add(current);
            }
            current += direction;
        }
        
        // If we exceeded max iterations, log warning but return what we found
        if (iterations >= maxDistance + 10)
        {
            Debug.LogWarning($"DetectHazardTiles: Exceeded max iterations from {from} to {to}");
        }
        
        return hazards;
    }
    
    private static List<Vector3Int> DetectBlockedTiles(Vector3Int from, Vector3Int to, Tilemap tilemap)
    {
        var blocked = new List<Vector3Int>();
        
        // If positions are the same, return empty list
        if (from == to) return blocked;
        
        Vector3Int direction = new Vector3Int(
            to.x > from.x ? 1 : to.x < from.x ? -1 : 0,
            to.y > from.y ? 1 : to.y < from.y ? -1 : 0,
            0
        );
        
        // Safety check: if direction is zero, positions are the same or calculation failed
        if (direction == Vector3Int.zero) return blocked;
        
        // Calculate maximum distance to prevent infinite loops
        int dx = Mathf.Abs(to.x - from.x);
        int dy = Mathf.Abs(to.y - from.y);
        int maxDistance = Mathf.Max(dx, dy);
        int iterations = 0;
        
        Vector3Int current = from;
        while (current != to && iterations < maxDistance + 10) // Add buffer for safety
        {
            iterations++;
            TileInstance tile = TileManager.Instance?.GetTileInstance(current);
            if (tile != null && (tile.hasCharacter || tile.isReserved))
            {
                blocked.Add(current);
            }
            current += direction;
        }
        
        // If we exceeded max iterations, log warning but return what we found
        if (iterations >= maxDistance + 10)
        {
            Debug.LogWarning($"DetectBlockedTiles: Exceeded max iterations from {from} to {to}");
        }
        
        return blocked;
    }
    
    private static List<Vector3Int> GetNeighbors(Vector3Int cell, Tilemap tilemap)
    {
        var offsets = new Vector3Int[]
        {
            Vector3Int.right, Vector3Int.left,
            Vector3Int.up, Vector3Int.down,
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
}
