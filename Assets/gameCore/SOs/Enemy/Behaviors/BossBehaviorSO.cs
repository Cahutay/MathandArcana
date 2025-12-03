using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "BossBehaviorSO", menuName = "Scriptable Objects/Enemy/Behaviors/Boss")]
public class BossBehaviorSO : EnemyBehaviorSO
{
    [Header("Boss Phase System")]
    [Tooltip("Start at full down to less (e.g., Phase 1: 1.0, Phase 2: 0.5, Phase 3: 0.25)")]
    public List<BossPhase> phases = new List<BossPhase>();

    [Header("Phase Transition Settings")]
    [Tooltip("Should phase transitions be logged?")]
    public bool logPhaseTransitions = true;

    [Tooltip("Delay in seconds for transition (for animations, etc.)")]
    [Range(0f, 2f)]
    public float phaseTransitionDelay = 0.5f;

    [Header("Damage Capping")]
    [Tooltip("Cap damage to current phase threshold (prevents phase skipping)")]
    public bool capDamageToPhase = true;

    public override void Act(GameObject enemy, GameObject target, Tilemap tilemap)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller == null || target == null) return;

        bool hasPhases = phases != null && phases.Count > 0;

        if (hasPhases)
        {
            int newPhaseIndex = CalculatePhaseIndex(controller);
            int currentPhaseIndex = controller.instance.currentBossPhaseIndex;

            if (currentPhaseIndex == -1)
            {
                currentPhaseIndex = newPhaseIndex;
                controller.instance.currentBossPhaseIndex = newPhaseIndex;
            }

            // Phase transitions are now handled in EnemyController.TakeDamage
            // So we don't check for transitions here anymore

            BossPhase currentPhase = GetCurrentPhase(currentPhaseIndex);
            List<EnemyAbilitySO> activeAbilities = GetActiveAbilities(currentPhase);
            MovementPatternSO activeMovementPattern = GetActiveMovementPattern(currentPhase);

            // Store original values
            float originalAggression = aggression;
            float originalIntelligence = intelligence;
            float originalMobility = mobility;

            // Apply phase overrides
            if (currentPhase != null)
            {
                if (currentPhase.phaseAggression >= 0f) aggression = currentPhase.phaseAggression;
                if (currentPhase.phaseIntelligence >= 0f) intelligence = currentPhase.phaseIntelligence;
                if (currentPhase.phaseMobility >= 0f) mobility = currentPhase.phaseMobility;
            }

            MovementPatternSO originalMovementPattern = movementPattern;
            if (activeMovementPattern != null)
            {
                movementPattern = activeMovementPattern;
            }

            ExecuteBossBehavior(enemy, target, tilemap, controller, activeAbilities);

            // Restore original values
            aggression = originalAggression;
            intelligence = originalIntelligence;
            mobility = originalMobility;
            movementPattern = originalMovementPattern;
        }
        else
        {
            ExecuteBossBehavior(enemy, target, tilemap, controller, abilities);
        }
    }

    private void ExecuteBossBehavior(GameObject enemy, GameObject target, Tilemap tilemap,
    EnemyController controller, List<EnemyAbilitySO> activeAbilities)
    {
        // If channeling, don't do anything (handled in EnemyController)
        if (controller.instance.currentPendingAbility != null)
        {
            return;
        }

        footsprint fp = controller.enemyData.footprint;
        int range = controller.instance.data.attackRange;

        Vector3Int enemyCell = tilemap.WorldToCell(enemy.transform.position);
        Vector3Int playerCell = tilemap.WorldToCell(target.transform.position);

        Debug.Log($"[BOSS BEHAVIOR] {enemy.name} executing behavior. Phase: {controller.instance.currentBossPhaseIndex}, Active abilities: {activeAbilities.Count}");

        // Check melee range attack first
        if (rangeCheker.IsTargetInAttackRange(enemyCell, fp, playerCell, range))
        {
            Debug.Log($"[BOSS BEHAVIOR] {enemy.name} in melee range, attacking");
            var playerResources = target.GetComponent<PlayerResources>();
            if (playerResources != null)
            {
                float damage = controller.instance.data.damage;
                controller.StartCoroutine(controller.attackSequence(playerCell));
                playerResources.DamagePlayer((int)damage);
                PlayerMovement.Instance?.InterruptMovementOnDamage();
                Debug.Log($"{enemy.name} melee attacks for {damage}!");
                return;
            }
        }

        var context = GetSituationalContext(enemy, target, tilemap);

        // Try to use abilities
        if (activeAbilities != null && activeAbilities.Count > 0)
        {
            Debug.Log($"[BOSS BEHAVIOR] Checking {activeAbilities.Count} abilities");

            // Check each ability and log why it can't be used
            var availableAbilities = new List<EnemyAbilitySO>();

            foreach (var ability in activeAbilities)
            {
                if (ability == null)
                {
                    Debug.Log($"[BOSS BEHAVIOR] Skipping null ability");
                    continue;
                }

                // Check if ability is on cooldown (this is the key check we're adding)
                if (controller.IsAbilityOnCooldown(ability))
                {
                    int remainingCooldown = controller.GetAbilityCooldownRemaining(ability);
                    Debug.Log($"[BOSS BEHAVIOR] {ability.abilityName} is on cooldown ({remainingCooldown} turns remaining)");
                    continue;
                }

                // Check if ability can be used
                bool canUse = ability.CanUse(enemy, target, tilemap, context);
                if (canUse)
                {
                    availableAbilities.Add(ability);
                    Debug.Log($"[BOSS BEHAVIOR] {ability.abilityName} is ready and can be used");
                }
                else
                {
                    Debug.Log($"[BOSS BEHAVIOR] {ability.abilityName} cannot be used (failed CanUse check - likely range/health threshold)");
                }
            }

            Debug.Log($"[BOSS BEHAVIOR] Available abilities after filtering: {availableAbilities.Count}");

            if (availableAbilities.Count > 0)
            {
                // Try to use an available ability
                foreach (var ability in availableAbilities)
                {
                    Debug.Log($"[BOSS BEHAVIOR] Attempting to use {ability.abilityName}");

                    if (TryExecuteAbility(enemy, target, tilemap, ability))
                    {
                        Debug.Log($"[BOSS BEHAVIOR] Successfully used {ability.abilityName}!");
                        return;
                    }
                    else
                    {
                        Debug.Log($"[BOSS BEHAVIOR] Failed to execute {ability.abilityName}");
                    }
                }
            }
            else
            {
                // All abilities on cooldown or can't use - decide what to do
                Debug.Log($"[BOSS BEHAVIOR] No abilities available - checking behavior strategy");

                // If intelligent, try to maintain distance/positioning while waiting for cooldowns
                if (intelligence > 0.6f)
                {
                    int distanceToTarget = Mathf.Max(Mathf.Abs(playerCell.x - enemyCell.x), Mathf.Abs(playerCell.y - enemyCell.y));

                    // If we have ranged abilities, try to maintain optimal distance
                    bool hasRangedAbility = activeAbilities.Any(a => a != null && a.range > 2);

                    if (hasRangedAbility && distanceToTarget <= 2)
                    {
                        // Back away to optimal range
                        Debug.Log($"[BOSS BEHAVIOR] Intelligent positioning - backing away to optimal range");
                        if (context.safePosition != Vector3Int.zero)
                        {
                            ExecuteMovement(enemy, context.safePosition, tilemap);
                            return;
                        }
                    }
                    else if (hasRangedAbility && distanceToTarget > 5)
                    {
                        // Close in to medium range
                        Debug.Log($"[BOSS BEHAVIOR] Intelligent positioning - moving to medium range");
                        DecisionSystem.MakeDecision(enemy, target, tilemap, this);
                        return;
                    }
                    else
                    {
                        // Maintain current range - maybe strafe/circle
                        Debug.Log($"[BOSS BEHAVIOR] Intelligent positioning - maintaining distance");
                        if (context.flankingPosition != Vector3Int.zero && context.isFlankingOpportunity)
                        {
                            ExecuteMovement(enemy, context.flankingPosition, tilemap);
                            return;
                        }
                    }
                }

                // If aggressive and close enough, try melee
                if (aggression > 0.6f)
                {
                    int distanceToTarget = Mathf.Max(Mathf.Abs(playerCell.x - enemyCell.x), Mathf.Abs(playerCell.y - enemyCell.y));

                    if (distanceToTarget <= range + 1)
                    {
                        Debug.Log($"[BOSS BEHAVIOR] Aggressive - closing for melee attack");
                        DecisionSystem.MakeDecision(enemy, target, tilemap, this);
                        return;
                    }
                }
            }
        }
        else
        {
            Debug.Log($"[BOSS BEHAVIOR] No active abilities configured for this phase");
        }

        // Fallback behavior patterns based on health
        if (context.healthPercentage < lowHealthThreshold)
        {
            if (aggression > 0.6f)
            {
                Debug.Log($"{enemy.name} is low health but aggressive - charging!");
                DecisionSystem.MakeDecision(enemy, target, tilemap, this);
                return;
            }
            else if (intelligence > 0.6f)
            {
                Debug.Log($"{enemy.name} is low health and intelligent - retreating");
                if (context.safePosition != Vector3Int.zero)
                {
                    ExecuteMovement(enemy, context.safePosition, tilemap);
                    return;
                }
            }
        }

        // Default: move toward player
        Debug.Log($"[BOSS BEHAVIOR] Fallback - moving toward player");
        DecisionSystem.MakeDecision(enemy, target, tilemap, this);
    }

    private int CalculatePhaseIndex(EnemyController controller)
    {
        if (phases.Count == 0) return -1;

        float healthPercentage = controller.instance.currentHealth / controller.instance.data.Mhealth;
        int bestPhaseIndex = -1;
        float lowestQualifyingThreshold = float.MaxValue;

        for (int i = 0; i < phases.Count; i++)
        {
            if (healthPercentage <= phases[i].healthThreshold)
            {
                if (phases[i].healthThreshold < lowestQualifyingThreshold)
                {
                    lowestQualifyingThreshold = phases[i].healthThreshold;
                    bestPhaseIndex = i;
                }
            }
        }

        if (bestPhaseIndex == -1)
        {
            return 0;
        }

        return bestPhaseIndex;
    }

    private BossPhase GetCurrentPhase(int phaseIndex)
    {
        if (phaseIndex < 0 || phaseIndex >= phases.Count)
            return null;

        return phases[phaseIndex];
    }

    private List<EnemyAbilitySO> GetActiveAbilities(BossPhase phase)
    {
        if (phase != null && phase.phaseAbilities.Count > 0)
        {
            return phase.phaseAbilities;
        }

        return abilities;
    }

    private MovementPatternSO GetActiveMovementPattern(BossPhase phase)
    {
        if (phase != null && phase.phaseMovementPattern != null)
        {
            return phase.phaseMovementPattern;
        }
        return movementPattern;
    }

    public void CheckAndTransitionPhase(EnemyController controller, float oldHealth, float newHealth)
    {
        if (!HasPhases()) return;

        float maxHealth = controller.instance.data.Mhealth;
        float oldHealthPercent = oldHealth / maxHealth;
        float newHealthPercent = newHealth / maxHealth;

        int oldPhaseIndex = controller.instance.currentBossPhaseIndex;
        if (oldPhaseIndex == -1) oldPhaseIndex = 0;

        int newPhaseIndex = CalculatePhaseIndex(controller);

        // Check if we crossed a phase threshold
        if (newPhaseIndex != oldPhaseIndex && newPhaseIndex < phases.Count)
        {
            Debug.Log($"[BOSS PHASE] Health changed from {oldHealthPercent:F2} to {newHealthPercent:F2}, triggering phase transition");
            TransitionToPhase(controller.gameObject, newPhaseIndex, controller);
        }
    }

    public float CapDamageToPhase(EnemyController controller, float incomingDamage)
    {
        if (!capDamageToPhase || !HasPhases()) return incomingDamage;

        float currentHealth = controller.instance.currentHealth;
        float maxHealth = controller.instance.data.Mhealth;
        float currentHealthPercent = currentHealth / maxHealth;

        int currentPhaseIndex = controller.instance.currentBossPhaseIndex;
        if (currentPhaseIndex == -1) currentPhaseIndex = 0;

        // Find next phase threshold
        float nextThreshold = 0f;
        for (int i = currentPhaseIndex + 1; i < phases.Count; i++)
        {
            if (phases[i].healthThreshold < currentHealthPercent)
            {
                nextThreshold = phases[i].healthThreshold;
                break;
            }
        }

        float nextThresholdHP = nextThreshold * maxHealth;
        float maxAllowedDamage = currentHealth - nextThresholdHP;

        if (incomingDamage > maxAllowedDamage && maxAllowedDamage > 0)
        {
            Debug.Log($"[DAMAGE CAP] Incoming {incomingDamage} capped to {maxAllowedDamage} (stops at {nextThreshold * 100}% HP threshold)");
            return maxAllowedDamage;
        }

        return incomingDamage;
    }

    private void TransitionToPhase(GameObject enemy, int newPhaseIndex, EnemyController controller)
    {
        if (newPhaseIndex < 0 || newPhaseIndex >= phases.Count)
        {
            Debug.LogWarning($"[BOSS PHASE] Invalid phase index {newPhaseIndex} for {enemy.name}");
            return;
        }

        int oldPhaseIndex = controller.instance.currentBossPhaseIndex;
        controller.instance.currentBossPhaseIndex = newPhaseIndex;

        BossPhase newPhase = phases[newPhaseIndex];
        BossPhase oldPhase = oldPhaseIndex >= 0 && oldPhaseIndex < phases.Count ? phases[oldPhaseIndex] : null;

        if (logPhaseTransitions)
        {
            string oldPhaseName = oldPhase != null ? oldPhase.phaseName : "Initial";
            string message = string.IsNullOrEmpty(newPhase.phaseTransitionMessage)
                ? $"{enemy.name} transitions from {oldPhaseName} to {newPhase.phaseName}!"
                : newPhase.phaseTransitionMessage;

            float healthPercent = (controller.instance.currentHealth / controller.instance.data.Mhealth) * 100f;
            Debug.Log($"[BOSS PHASE] {message} (Health: {healthPercent:F1}%)");
        }

        controller.OnPhaseTransition(oldPhaseIndex, newPhaseIndex, newPhase);

        if (phaseTransitionDelay > 0f)
        {
            var mono = enemy.GetComponent<MonoBehaviour>();
            if (mono != null)
            {
                mono.StartCoroutine(PhaseTransitionDelay(enemy, phaseTransitionDelay));
            }
        }

        if (newPhase.triggerVisualEffect)
        {
            Debug.Log($"[BOSS PHASE] Visual effect triggered for {newPhase.phaseName}");
        }
    }

    private System.Collections.IEnumerator PhaseTransitionDelay(GameObject enemy, float delay)
    {
        var controller = enemy.GetComponent<EnemyController>();
        if (controller != null)
        {
            controller.isAction = true;
        }

        yield return new UnityEngine.WaitForSeconds(delay);

        if (controller != null)
        {
            controller.isAction = false;
        }
    }

    public int GetCurrentPhaseIndex(EnemyController controller)
    {
        if (controller == null || controller.instance == null)
            return -1;
        return controller.instance.currentBossPhaseIndex;
    }

    public string GetCurrentPhaseName(EnemyController controller)
    {
        int phaseIndex = GetCurrentPhaseIndex(controller);
        if (phaseIndex >= 0 && phaseIndex < phases.Count)
        {
            return phases[phaseIndex].phaseName;
        }
        return "Unknown Phase";
    }

    public void ResetPhase(EnemyController controller)
    {
        if (controller != null && controller.instance != null)
        {
            controller.instance.currentBossPhaseIndex = -1;
        }
    }

    public bool HasPhases()
    {
        return phases != null && phases.Count > 0;
    }

    public int GetPhaseCount()
    {
        return phases != null ? phases.Count : 0;
    }

    public bool ValidatePhaseOrder()
    {
        if (phases == null || phases.Count <= 1) return true;

        for (int i = 0; i < phases.Count - 1; i++)
        {
            if (phases[i].healthThreshold < phases[i + 1].healthThreshold)
            {
                Debug.LogWarning($"[BOSS PHASE] Phase order invalid: Phase {i} threshold ({phases[i].healthThreshold}) " +
                    $"is lower than Phase {i + 1} threshold ({phases[i + 1].healthThreshold}). " +
                    "Phases should be ordered from highest to lowest threshold.");
                return false;
            }
        }

        return true;
    }
}