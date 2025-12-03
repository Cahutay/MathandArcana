using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "EnemyBehavior", menuName = "Scriptable Objects/Enemy/EnemyBehavior")]
public abstract class EnemyBehaviorSO : ScriptableObject
{
    [Header("Core Parameters")]
    [Range(0f, 1f)] public float aggression = 0.5f;
    [Range(0f, 1f)] public float intelligence = 0.5f;
    [Range(0f, 1f)] public float mobility = 0.5f;
    
    [Header("Behavior Components")]
    public MovementPatternSO movementPattern = null;
    public List<EnemyAbilitySO> abilities = new List<EnemyAbilitySO>();
    
    [Header("Decision Thresholds")]
    [Range(0f, 1f)] public float lowHealthThreshold = 0.3f;
    [Range(0f, 1f)] public float dangerThreshold = 0.7f;
    [Range(1, 10)] public int maxFlankingDistance = 3;
    
    public abstract void Act(GameObject enemy, GameObject target, Tilemap tilemap);
    

    protected SituationalContext GetSituationalContext(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return new SituationalContext();
        
        return SituationalAwareness.AnalyzeSituation(enemy, target, tilemap, this);
    }
    protected bool ExecuteMovement(GameObject enemy, Vector3Int targetCell, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;
        
        return controller.MoveTo(targetCell);
    }
    protected bool TryExecuteAbility(GameObject enemy, GameObject target, Tilemap tilemap, EnemyAbilitySO ability)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null) return false;
        
        return controller.TryUseAbility(ability, target);
    }
}

[System.Serializable]
public class SituationalContext
{
    public float healthPercentage;
    public float dangerLevel;
    public bool isFlankingOpportunity;
    public bool isCrowded;
    public bool hasLineOfSight;
    public Vector3Int safePosition;
    public Vector3Int flankingPosition;
    public List<Vector3Int> hazardTiles = new List<Vector3Int>();
    public List<Vector3Int> blockedTiles = new List<Vector3Int>();
}
