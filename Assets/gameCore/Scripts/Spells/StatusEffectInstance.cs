using UnityEngine;
using System.Linq;

public class StatusEffectInstance
{
    public StatusEffectsSO source;
    public int remainingTurns;
    public int modifier;

    public StatusEffectInstance(StatusEffectsSO source)
    {
        this.source = source;
        this.remainingTurns = source.durationInTurns;
        this.modifier = source.potency;
    }

    public void OnApply(EnemyInstance target)
    {
        Debug.Log($"[STATUS APPLY] {source.type} effect applied to {target.data.name}");

        if (source.type == StatusEffectType.Stunned)
        {
            target.isStunned = true;
            Debug.Log($"[STATUS] {target.data.name} is now STUNNED! isStunned flag set to: {target.isStunned}");
        }
        else if (source.type == StatusEffectType.Burn)
        {
            Debug.Log($"[STATUS] {target.data.name} is now BURNING! Will take {modifier} damage per turn for {remainingTurns} turns");
        }
        else if (source.type == StatusEffectType.Cold)
        {
            Debug.Log($"[STATUS] {target.data.name} is now COLD! {modifier}% chance to slip each turn for {remainingTurns} turns");
        }
    }

    /// <summary>
    /// Returns true if the effect killed the target
    /// </summary>
    public bool OnTurnStart(EnemyInstance target, EnemyController controller)
    {
        // Safety check - if target or controller is null/destroyed, force expiration
        if (target == null || controller == null)
        {
            Debug.Log($"[STATUS] Target or controller is null - forcing expiration");
            remainingTurns = 0;
            return false;
        }

        // If already dead, don't process
        if (target.currentHealth <= 0)
        {
            Debug.Log($"[STATUS] {target.data.name} already dead - skipping effect");
            remainingTurns = 0;
            return false;
        }

        float previousHealth = target.currentHealth;
        bool causedDeath = false;

        switch (source.type)
        {
            case StatusEffectType.Burn:
                // Apply damage through controller so death is handled properly
                Debug.Log($"[BURN] {target.data.name} takes {modifier} burn damage! {previousHealth} HP");

                controller.TakeDamage(modifier);

                // Check if burn killed the enemy
                if (target.currentHealth <= 0)
                {
                    Debug.Log($"[BURN KILL] {target.data.name} was killed by burn damage!");
                    causedDeath = true;
                    remainingTurns = 0; // Force expiration
                    return true; // Return immediately - enemy is dead
                }
                break;

            case StatusEffectType.Cold:
                int roll = Random.Range(0, 100);
                if (roll < modifier)
                {
                    target.isStunned = true;
                    Debug.Log($"[COLD] {target.data.name} slipped and is now STUNNED! (Roll: {roll}/{modifier}%)");
                }
                break;
        }

        // Decrement AFTER processing the effect
        remainingTurns--;
        Debug.Log($"[STATUS] {source.type} effect on {target.data.name}: {remainingTurns} turns remaining");

        return causedDeath;
    }

    public void OnExpire(EnemyInstance target)
    {
        // Safety check - don't access destroyed objects
        if (target == null || target.currentHealth <= 0)
        {
            Debug.Log($"[STATUS] Skipping expiration - target is null or dead");
            return;
        }

        if (source.type == StatusEffectType.Stunned || source.type == StatusEffectType.Cold)
        {
            target.isStunned = false;
            Debug.Log($"[STATUS] {source.type} effect expired! {target.data.name} is no longer stunned.");
        }
        else
        {
            Debug.Log($"[STATUS] {source.type} effect expired on {target.data.name}.");
        }
    }

    public bool IsExpired => remainingTurns <= 0;
}