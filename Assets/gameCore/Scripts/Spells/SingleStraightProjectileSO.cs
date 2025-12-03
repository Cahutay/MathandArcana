using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "SingleProjectileStraightSO", menuName = "Scriptable Objects/Spells/SingleProjectileStraight")]
public class SingleProjectileStraightSO : SpellBehavior
{
    
    public float projectileSpeed = 5f;

    public override void Cast(GameObject caster, Vector3Int targetCell, Tilemap tilemap, SpellInstance spellInstance, SpellEffectManager e)
    {
        Vector3 spawnPos = caster.transform.position;
        Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetCell);
        Vector3 direction = (targetWorldPos - spawnPos).normalized;
        Vector3 endWorldPos = spawnPos + direction * spellInstance.spell.straightRange;

        GameObject projectile = Instantiate(spellInstance.spell.projectilePrefab, spawnPos, Quaternion.identity);
        Animator projAnimator = projectile.GetComponent<Animator>();
        if (projAnimator != null && !string.IsNullOrEmpty(spellInstance.spell.animationTriggerName))
        {
            projAnimator.SetTrigger(spellInstance.spell.animationTriggerName);
        }

        Projectile projScript = projectile.GetComponent<Projectile>();
        if (projScript != null)
        {
            projScript.Launch(caster,endWorldPos, spellInstance,projectileSpeed, tilemap, e);
        }
        else
        {
            Debug.Log(":}");
        }
        
    }
}