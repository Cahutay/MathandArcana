using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class EnemyInstance
{
    public EnemyDataSO data;
    public float currentHealth;
    public ItemInstance dropItem;

    public bool isStunned = false;
    public bool isSlowed = false;

    public List<StatusEffectInstance> activeEffects = new();

    // Boss phase tracking
    public int currentBossPhaseIndex = -1;

    public EnemyInstance(EnemyDataSO data, ItemInstance genItem)
    {
        this.data = data;
        this.currentHealth = data.Mhealth;
        this.dropItem = genItem;
    }

    public void ApplyEffect(StatusEffectsSO effectSO, int? modifiedDuration, int? modifiedPotency)
    {
        UnityEngine.Debug.Log($"ApplyEffect called on enemy {data?.name ?? "UNKNOWN"}. Effect type: {effectSO?.type}, Duration: {effectSO?.durationInTurns}, Potency: {effectSO?.potency}");
        var effect = new StatusEffectInstance(effectSO);
        effect.remainingTurns += modifiedDuration ?? 0;
        effect.modifier += modifiedPotency ?? 0;
        activeEffects.Add(effect);
        UnityEngine.Debug.Log($"Added effect {effectSO.type} to enemy {data?.name ?? "UNKNOWN"}. Total active effects: {activeEffects.Count}");
        effect.OnApply(this);
    }
    public bool TickEffects(EnemyController controller)
    {
        if (controller == null)
        {
            UnityEngine.Debug.LogWarning("[STATUS] TickEffects called with null controller!");
            return false;
        }

        var effectsCopy = activeEffects.ToList();
        bool enemyDied = false;

        foreach (var effect in effectsCopy)
        {
            if (enemyDied || currentHealth <= 0)
            {
                UnityEngine.Debug.Log($"[STATUS] Enemy died - stopping effect processing");
                break;
            }

            bool causedDeath = effect.OnTurnStart(this, controller);

            if (causedDeath)
            {
                UnityEngine.Debug.Log($"[STATUS] Effect {effect.source.type} killed the enemy!");
                enemyDied = true;
                // Clear all remaining effects since enemy is dead
                activeEffects.Clear();
                break;
            }

            // Remove expired effects
            if (effect.IsExpired && activeEffects.Contains(effect))
            {
                effect.OnExpire(this);
                activeEffects.Remove(effect);
            }
        }

        return enemyDied;
    }

    public PendingAbility currentPendingAbility = null;
}
[System.Serializable]
public class PendingAbility
{
    public EnemyAbilitySO ability;
    public List<Vector3Int> targetCells; 
    public int turnsRemaining;
    public GameObject targetObject; 

    public PendingAbility(EnemyAbilitySO ability, List<Vector3Int> cells, int turns, GameObject target)
    {
        this.ability = ability;
        this.targetCells = cells;
        this.turnsRemaining = turns;
        this.targetObject = target;
    }
}
