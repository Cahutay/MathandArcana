using UnityEngine;
using System.Collections.Generic;

public static class ElementalSystem
{
    public const float WEAKNESS_MULTIPLIER = 1.20f;
    private static readonly Dictionary<SpellElement, List<SpellElement>> weaknessChart = new Dictionary<SpellElement, List<SpellElement>>()
    {
        { SpellElement.Fire, new List<SpellElement> { SpellElement.Water, SpellElement.Earth } },
        { SpellElement.Water, new List<SpellElement> { SpellElement.Lightning, SpellElement.Nature } },
        { SpellElement.Lightning, new List<SpellElement> { SpellElement.Earth, SpellElement.Wind } },
        { SpellElement.Earth, new List<SpellElement> { SpellElement.Fire, SpellElement.Water } },
        { SpellElement.Nature, new List<SpellElement> { SpellElement.Fire, SpellElement.Ice } },
        { SpellElement.Ice, new List<SpellElement> { SpellElement.Fire, SpellElement.Lightning } },
        { SpellElement.Wind, new List<SpellElement> { SpellElement.Ice, SpellElement.Earth } },
        { SpellElement.Otherworldly, new List<SpellElement>() } 
    };

    public static float CalculateDamage(float baseDamage, SpellElement spellElement, SpellElement enemyElement, bool isNeutralEnemy)
    {
        if (isNeutralEnemy)
        {
            Debug.Log($"[ELEMENTAL] Enemy is neutral  no bonus/penalty");
            return baseDamage;
        }

        if (IsWeakTo(enemyElement, spellElement))
        {
            float finalDamage = baseDamage * WEAKNESS_MULTIPLIER;
            Debug.Log($"[ELEMENTAL] {enemyElement} weak to {spellElement}! {baseDamage} ? {finalDamage} (+{(WEAKNESS_MULTIPLIER - 1f) * 100}%)");
            return finalDamage;
        }

        Debug.Log($"[ELEMENTAL] No weakness. {spellElement} vs {enemyElement} = {baseDamage} damage");
        return baseDamage;
    }

    public static bool IsWeakTo(SpellElement targetElement, SpellElement attackElement)
    {
        if (weaknessChart.TryGetValue(targetElement, out var weaknesses))
        {
            return weaknesses.Contains(attackElement);
        }
        return false;
    }

    public static string GetWeaknessIndicator(SpellElement targetElement, SpellElement attackElement)
    {
        return IsWeakTo(targetElement, attackElement) ? "WEAK!" : "";
    }
}