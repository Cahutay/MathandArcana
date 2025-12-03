using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "SpellBehavior", menuName = "Scriptable Objects/SpellBehavior")]
public abstract class SpellBehavior : ScriptableObject
{
    public abstract void Cast(GameObject caster, Vector3Int targetTile, Tilemap tile, SpellInstance spell, SpellEffectManager spm);
}
