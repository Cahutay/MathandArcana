using NUnit.Framework;
using UnityEngine;

public class SpellDataTesting
{
    [Test]
    public void Spell_Initialization_SetsPropertiesCorrectly()
    {
        var spell = ScriptableObject.CreateInstance<Spell>();
        spell.spellName = "Fireball";
        spell.description = "Deals fire damage";
        spell.damage = 50f;
        spell.manaCost = 20f;
        spell.cooldown = 2f;
        spell.straightRange = 3;
        spell.tileCastedReach = 2;
        spell.AoELength = 1;

        Assert.AreEqual("Fireball", spell.spellName);
        Assert.AreEqual("Deals fire damage", spell.description);
        Assert.AreEqual(50f, spell.damage);
        Assert.AreEqual(20f, spell.manaCost);
        Assert.AreEqual(2f, spell.cooldown);
        Assert.AreEqual(3, spell.straightRange);
        Assert.AreEqual(2, spell.tileCastedReach);
        Assert.AreEqual(1, spell.AoELength);

        Object.DestroyImmediate(spell);
    }

    [Test]
    public void SpellInstance_Initialization_SetsSpellReference()
    {
        var spell = ScriptableObject.CreateInstance<Spell>();
        var instance = new SpellInstance(spell);

        Assert.AreEqual(spell, instance.spell);
        Object.DestroyImmediate(spell);
    }

    [Test]
    public void SpellInstance_CooldownBehavior_Works()
    {
        var spell = ScriptableObject.CreateInstance<Spell>();
        spell.cooldown = 5f;
        var instance = new SpellInstance(spell);

        Assert.IsTrue(instance.IsReady);
        instance.StartCooldown();
        Assert.IsFalse(instance.IsReady);
        instance.currentCooldown = 0f;
        instance.TickCooldown();
        Assert.IsTrue(instance.IsReady);

        Object.DestroyImmediate(spell);
    }
}