using UnityEngine;

public class SpellInstance
{
    public Spell spell;
    public float currentCooldown;
    public float modifiedDamage;
    public bool isModified = false;
    public float SetModifiedDamage(float result)
    {
        return modifiedDamage = result + spell.damage;
    }
    public float getDamage() 
    { 
        if (isModified)
            return modifiedDamage; 
        else 
            return spell.damage;
    }
    public SpellInstance(Spell spell)
    {
        this.spell = spell;
        this.currentCooldown = 0f;
    }

    public bool IsReady => currentCooldown <= 0f;

    public void StartCooldown()
    {
        currentCooldown = spell.cooldown;
    }

    public void TickCooldown()
    {
        if (currentCooldown > 0f)
            currentCooldown -= 1f; 
    }
}