using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class BossPhase
{
    [Header("Phase Identification")]
    [Tooltip("Pahse name, sulat ayos (e.g., 'Phase 1: Normal', 'Phase 2: Enraged')")]
    public string phaseName = "Phase 1";
    
    [Header("Activation Threshold")]
    [Tooltip("(0.0 = 0%, 1.0 = 100%)")]
    [Range(0f, 1f)]
    public float healthThreshold = 1.0f;
    
    [Header("Phase-Specific Abilities")]
    [Tooltip("Abilities available in this phase. Empty list means no abilities.")]
    public List<EnemyAbilitySO> phaseAbilities = new List<EnemyAbilitySO>();
    
    [Header("Phase-Specific Movement")]
    [Tooltip("Movement pattern for this phase. If null, default")]
    public MovementPatternSO phaseMovementPattern;
    
    [Header("Phase Behavior Parameters")]
    [Tooltip("Override behavior parameters for this phase. If all are -1, uses behavior defaults.")]
    [Range(-1f, 1f)] public float phaseAggression = -1f;
    [Range(-1f, 1f)] public float phaseIntelligence = -1f;
    [Range(-1f, 1f)] public float phaseMobility = -1f;
    
    [Header("Phase Transition")]
    [Tooltip("Message to flex")]
    public string phaseTransitionMessage = "";
    
    [Tooltip("Visual effect or animation?")]
    public bool triggerVisualEffect = false;
}

