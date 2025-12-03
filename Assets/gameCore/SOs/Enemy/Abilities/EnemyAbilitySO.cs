using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "EnemyAbility", menuName = "Scriptable Objects/Enemy/Ability")]
public abstract class EnemyAbilitySO : ScriptableObject
{
    [Header("Ability Parameters")]
    public string abilityName;
    [TextArea(3, 5)] public string description;

    [Header("Cooldown & Range")]
    [Range(0, 10)] public int cooldownTurns = 3;
    [Range(1, 10)] public int range = 1;

    [Header("Usage Conditions")]
    [Range(0f, 1f)] public float healthThreshold = 0.5f;
    [Range(0f, 1f)] public float dangerThreshold = 0.3f;
    public bool requiresLineOfSight = true;
    public bool canUseWhileStunned = false;

    [Header("Targeting")]
    public bool attempt = false;
    public int turns = 1;

    // Storage for attempted abilities - stores target position when attempt = true
    private Dictionary<GameObject, Vector3Int> storedTargets = new Dictionary<GameObject, Vector3Int>();

    public abstract bool CanUse(GameObject enemy, GameObject target, Tilemap tilemap, SituationalContext context);
    public abstract bool Execute(GameObject enemy, GameObject target, Tilemap tilemap);
    public abstract void OnCooldownComplete(GameObject enemy);
    public abstract List<Vector3Int> GetTargetCells(GameObject enemy, GameObject target, Tilemap tilemap);
    protected Vector3Int GetOrStoreTarget(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        if (storedTargets.ContainsKey(enemy))
        {
            Debug.Log($"[{abilityName}] Using stored target: {storedTargets[enemy]}");
            return storedTargets[enemy];
        }

        Vector3Int targetPos = tilemap.WorldToCell(target.transform.position);
        storedTargets[enemy] = targetPos;
        Debug.Log($"[{abilityName}] Storing new target: {targetPos}");
        return targetPos;
    }

   
    protected void ClearStoredTarget(GameObject enemy)
    {
        if (storedTargets.ContainsKey(enemy))
        {
            storedTargets.Remove(enemy);
            Debug.Log($"[{abilityName}] Cleared stored target for {enemy.name}");
        }
    }

    protected bool HasStoredTarget(GameObject enemy)
    {
        return storedTargets.ContainsKey(enemy);
    }
}