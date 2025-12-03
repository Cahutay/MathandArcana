using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Spell")]
public class Spell : ScriptableObject
{
    public string spellName;
    public string description;
    public Sprite spelltype;
    public Sprite icon;
    public float damage;
    public float manaCost;
    public float cooldown;
    public SpellElement element;
    public Sprite elementicon;
    public SpellType spellType;
    public SpellTier spelltier;
    public GameObject projectilePrefab;
    public GameObject muzzleFirePrefab;
    public GameObject impactVFXPrefab;
    public string animationTriggerName;
    public SpellBehavior behavior;
    public List<SecondaryEffects> secondaryBehavior;
    public float castTime = 0.3f; //change as needed
    public int straightRange;
    public int tileCastedReach;
    public bool tileCastTargetempty;    
    public int AoELength;
    public AoeShape aoeShape;
    public bool selfAoE;

}

public enum SpellType
{
    Straight,
    TileSpecific,
    AoE
}
public enum AoeShape
{ 
    Circle,
    Square,
    Line,
    Cross,
    Cone,
    Diamond

}



public enum SpellElement
{
    Fire,
    Ice,
    Wind,
    Earth,
    Water,
    Nature,
    Lightning,
    Otherworldly
}

public enum SpellTier
{
    Basic,
    Advance,
    Master
}