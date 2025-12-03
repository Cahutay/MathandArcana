using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "MovementPattern", menuName = "Scriptable Objects/Enemy/Movement Pattern")]
public abstract class MovementPatternSO : ScriptableObject
{
    [Header("Pattern Parameters")]
    [Range(0f, 1f)] public float cautionLevel = 0.5f;

    [Range(1, 10)] public int maxMovementDistance = 3;
    
    public abstract Vector3Int CalculateTargetPosition(
        GameObject enemy,
        Vector3Int currentPos, 
        Vector3Int targetPos, 
        Tilemap tilemap, 
        SituationalContext context
    );
    protected bool IsFootprintValid(GameObject enemy, Vector3Int pos, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;

        var footprint = controller.enemyData.footprint.width > 0
            ? controller.enemyData.footprint
            : new footsprint { width = 1, height = 1 };

        return controller.isAreaWalkable(pos, footprint);
    }

    public abstract bool ShouldAvoidHazards(SituationalContext context);
    public abstract bool ShouldFlank(SituationalContext context);
    public abstract bool ShouldRetreat(SituationalContext context);
}
