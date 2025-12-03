using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "SingleTileSpecificSpell", menuName = "Scriptable Objects/Spells/SingleTileSpecificSpell")]
public class SingleTileSpecificSpell : SpellBehavior
{
      
    public override void Cast(GameObject caster, Vector3Int targetCell, Tilemap tilemap, SpellInstance spell, SpellEffectManager e)
    {

        Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetCell);
        GameObject projectile = Instantiate(spell.spell.projectilePrefab, targetWorldPos, Quaternion.identity);
        Animator projAnimator = projectile.GetComponent<Animator>();
        if (projAnimator != null && !string.IsNullOrEmpty(spell.spell.animationTriggerName))
        {
            projAnimator.SetTrigger(spell.spell.animationTriggerName);
        }

        SingleTile singleTile = projectile.GetComponent<SingleTile>();
        if (singleTile != null)
        {
            singleTile.invokeCast(targetWorldPos,spell, tilemap, e);
        }
        else
        {
            Debug.Log("YUNH PREFAB AAAAAAAAAAAA");
        }
    }
}