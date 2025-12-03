using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;

public static class DecisionSystem
{
    public static void MakeDecision(GameObject enemy, GameObject target, Tilemap tilemap, EnemyBehaviorSO behavior)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return;

        if (controller.instance.currentPendingAbility != null)
        {
            Debug.Log($"[DECISION] {enemy.name} is channeling {controller.instance.currentPendingAbility.ability.abilityName}, skipping turn.");
            return; 
        }


        var context = SituationalAwareness.AnalyzeSituation(enemy, target, tilemap, behavior);
        Debug.Log($"[DECISION] Making decision for {enemy.name}");
        if (TryUseAbilities(enemy, target, tilemap, behavior, context))
        {
            Debug.Log("[DECISION] Ability used, skipping movement");
            return; 
        }
        
        // Decide on movement
        Vector3Int targetPosition = CalculateMovementTarget(enemy, target, tilemap, behavior, context);
        Debug.Log($"[DECISION] Calculated target position: {targetPosition}");
        // Execute movement
        if (targetPosition != Vector3Int.zero)
        {
            Debug.Log($"[DECISION] Calling MoveTo with target {targetPosition}");
            controller.MoveTo(targetPosition);
        }
        else
        {
            Debug.LogWarning($"[DECISION] Target position is zero, cannot move");
        }
    }
    
    private static bool TryUseAbilities(GameObject enemy, GameObject target, Tilemap tilemap, EnemyBehaviorSO behavior, SituationalContext context)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;
        

        var availableAbilities = behavior.abilities.Where(ability => 
            ability != null && 
            ability.CanUse(enemy, target, tilemap, context)
        ).ToList();
        
        if (availableAbilities.Count == 0) return false;
        

        foreach (var ability in availableAbilities)
        {
            if (controller.TryUseAbility(ability, target))
            {
                return true;
            }
        }
        
        return false;
    }
    
    private static Vector3Int CalculateMovementTarget(GameObject enemy, GameObject target, Tilemap tilemap, EnemyBehaviorSO behavior, SituationalContext context)
    {
        Vector3Int currentPos = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int targetPos = tilemap.WorldToCell(target.transform.position);
        Debug.Log($"[MOVEMENT CALC] Current: {currentPos}, Target: {targetPos}");

        // Check if we should retreat
        if (behavior.movementPattern != null && behavior.movementPattern.ShouldRetreat(context))
        {
            Debug.Log("[MOVEMENT CALC] Should retreat");
            return CalculateRetreatPosition(enemy,currentPos, targetPos, tilemap, context);
        }
        
        // Check if we should flank
        if (behavior.movementPattern != null && behavior.movementPattern.ShouldFlank(context))
        {
            Debug.Log("[MOVEMENT CALC] Should flank");
            return CalculateFlankingPosition(enemy, currentPos, targetPos, tilemap, context);
        }
        
        // Use movement pattern to calculate target position
        if (behavior.movementPattern != null)
        {
            Debug.Log($"[MOVEMENT CALC] Using movement pattern: {behavior.movementPattern.name}");
            return behavior.movementPattern.CalculateTargetPosition(enemy,currentPos, targetPos, tilemap, context);
        }

        // Fallback to direct movement
        Debug.Log("[MOVEMENT CALC] Using direct movement fallback");
        return CalculateDirectMovement(enemy, currentPos, targetPos, tilemap);
    }
    
    private static Vector3Int CalculateRetreatPosition(GameObject enemy,Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, SituationalContext context)
    {
        // Move away from target
        Vector3Int awayDirection = new Vector3Int(
            currentPos.x > targetPos.x ? 1 : currentPos.x < targetPos.x ? -1 : 0,
            currentPos.y > targetPos.y ? 1 : currentPos.y < targetPos.y ? -1 : 0,
            0
        );
        
        Vector3Int retreatPos = currentPos + awayDirection;

        // Validate retreat position
        if (IsValidPosition(enemy, retreatPos, tilemap))
        {
            return retreatPos;
        }
        
        // Try alternative directions
        var alternatives = GetAlternativeDirections(awayDirection);
        foreach (var alt in alternatives)
        {
            Vector3Int altPos = currentPos + alt;
            if (IsValidPosition(enemy, altPos, tilemap))
            {
                return altPos;
            }
        }
        
        return Vector3Int.zero; // Can't retreat
    }
    
    private static Vector3Int CalculateFlankingPosition(GameObject enemy,Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap, SituationalContext context)
    {
        if (context.flankingPosition != Vector3Int.zero)
        {
            Vector3Int direction = new Vector3Int(
                context.flankingPosition.x > currentPos.x ? 1 : context.flankingPosition.x < currentPos.x ? -1 : 0,
                context.flankingPosition.y > currentPos.y ? 1 : context.flankingPosition.y < currentPos.y ? -1 : 0,
                0
            );
            
            Vector3Int flankPos = currentPos + direction;
            if (IsValidPosition(enemy,flankPos, tilemap))
            {
                return flankPos;
            }
        }
        
        return Vector3Int.zero; // Can't flank
    }
    
    private static Vector3Int CalculateDirectMovement(GameObject enemy,Vector3Int currentPos, Vector3Int targetPos, Tilemap tilemap)
    {
        Vector3Int direction = new Vector3Int(
            targetPos.x > currentPos.x ? 1 : targetPos.x < currentPos.x ? -1 : 0,
            targetPos.y > currentPos.y ? 1 : targetPos.y < currentPos.y ? -1 : 0,
            0
        );
        
        Vector3Int nextPos = currentPos + direction;
        if (IsValidPosition(enemy, nextPos, tilemap))
        {
            return nextPos;
        }
        
        
        var alternatives = GetAlternativeDirections(direction);
        foreach (var alt in alternatives)
        {
            Vector3Int altPos = currentPos + alt;
            if (IsValidPosition(enemy, altPos, tilemap))
            {
                // Prefer positions that still get closer to target
                int altDistance = Mathf.Max(Mathf.Abs(altPos.x - targetPos.x), Mathf.Abs(altPos.y - targetPos.y));
                int currentDistance = Mathf.Max(Mathf.Abs(currentPos.x - targetPos.x), Mathf.Abs(currentPos.y - targetPos.y));
                
              
                if (altDistance <= currentDistance + 1) 
                {
                    return altPos;
                }
            }
        }
        
        return Vector3Int.zero; // Can't move
    }

    private static bool IsValidPosition(GameObject enemy, Vector3Int position, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        var footprint = controller.enemyData.footprint.width > 0
            ? controller.enemyData.footprint
            : new footsprint { width = 1, height = 1 };

        // Use EnemyController's real walkability rules
        return controller.isAreaWalkable(position, footprint);
    }
    private static List<Vector3Int> GetAlternativeDirections(Vector3Int primaryDirection)
    {
        var alternatives = new List<Vector3Int>();
        
        // Add perpendicular directions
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
        
        // Add diagonal alternatives
        alternatives.Add(new Vector3Int(1, 1, 0));
        alternatives.Add(new Vector3Int(-1, 1, 0));
        alternatives.Add(new Vector3Int(1, -1, 0));
        alternatives.Add(new Vector3Int(-1, -1, 0));
        
        return alternatives;
    }
}
