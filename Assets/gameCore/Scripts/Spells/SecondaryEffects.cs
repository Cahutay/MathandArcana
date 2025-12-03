using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "SecondaryEffects", menuName = "Scriptable Objects/Spells/ShadowHandBlink")]
public abstract class SecondaryEffects : ScriptableObject
{
   public abstract void Manifest(GameObject caster, Vector3Int? targetTile,Vector3Int dir, Tilemap tile, SpellInstance spell);
   
   // Overload that accepts an optional enemy reference (for effects that need it before enemy is destroyed)
   public virtual void Manifest(GameObject caster, Vector3Int? targetTile, Vector3Int dir, Tilemap tile, SpellInstance spell, EnemyController hitEnemy)
   {
       // Default implementation just calls the base Manifest
       // Override this in subclasses that need the enemy reference
       Manifest(caster, targetTile, dir, tile, spell);
   }
}
