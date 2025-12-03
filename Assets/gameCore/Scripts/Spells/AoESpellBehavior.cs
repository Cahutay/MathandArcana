using System.Collections;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "AoESpellBehavior", menuName = "Scriptable Objects/Spells/AoESpellBehavior")]
public class AoESpellBehavior : SpellBehavior
{

    [Header("AoE Settings")]
    public AoeShape shape;
    public bool centered = true;
    public bool sequenced = false;
    public float deleypertayle = 0.1f;

    public override void Cast(GameObject caster, Vector3Int targetCell, Tilemap tilemap, SpellInstance spell, SpellEffectManager spm)
    {
        int aoeRadius = spell.spell.AoELength;
        shape = spell.spell.aoeShape;

        Vector3Int centerCell;
        Vector3Int direction = Vector3Int.zero;

        if (spell.spell.selfAoE && caster != null)
        {
            centerCell = tilemap.WorldToCell(caster.transform.position);
            if (shape == AoeShape.Line || shape == AoeShape.Cone)
            {
                direction = targetCell - centerCell;

    
                Debug.Log($"AoE self-cast direction: {direction}");
                if (direction == Vector3Int.zero)
                { direction = Vector3Int.up; Debug.Log("got up"); }
            }
        }
        else
        {
            centerCell = targetCell;
            if (shape == AoeShape.Line || shape == AoeShape.Cone)
            {
                if (caster != null)
                {
                    Vector3Int casterCell = tilemap.WorldToCell(caster.transform.position);
                    direction = targetCell - casterCell;
                    
                }
                else
                {
                    direction = Vector3Int.up;
                }
            }
        }

        List<Vector3Int> aoeTiles = GetAoETiles(centerCell, aoeRadius, direction);

        if (!centered)
        {
            aoeTiles.Remove(centerCell);
        }

        Debug.Log($"AoE Spell hitting {aoeTiles.Count} tiles");
        if (spell.spell.projectilePrefab != null)
        {
            SpawnProjectileVisual(spell, tilemap, centerCell, aoeTiles, shape);
        }

        HashSet<EnemyController> hitEnemies = new HashSet<EnemyController>();
        if (sequenced)
        {
            MonoBehaviour runner = caster.GetComponent<MonoBehaviour>();
            if (runner != null && spell.spell.selfAoE)
            {
                runner.StartCoroutine(ProcessTilesSequentially(aoeTiles, tilemap, spell, spm, hitEnemies, caster, centerCell,direction));
            }
            else
            {
                Debug.LogError("Caster doesn't have a MonoBehaviour to run coroutine!");
            }
        }
        else
        {
            foreach (var tile in aoeTiles)
            {
                ApplyEffectToTile(tile, tilemap, spell, spm, hitEnemies);
            }

            // Apply secondary effects immediately for non-sequenced spells
            if (spell.spell.secondaryBehavior != null)
            {
                foreach (var secondary in spell.spell.secondaryBehavior)
                {
                    if (secondary != null)
                    {
                        secondary.Manifest(caster, centerCell,direction, tilemap, spell);
                    }
                }
            }
        }
    }

    private void SpawnProjectileVisual(SpellInstance spell, Tilemap tilemap, Vector3Int centerCell, List<Vector3Int> aoeTiles, AoeShape shape)
    {
        GameObject projectile = null;

            //processed per type :) it hurts 
        if (shape == AoeShape.Line && sequenced && aoeTiles.Count > 0)
        {
            Vector3 startWorldPos = tilemap.GetCellCenterWorld(centerCell);
            Vector3Int endCell = aoeTiles[aoeTiles.Count - 1];
            Vector3 endWorldPos = tilemap.GetCellCenterWorld(endCell);

            projectile = Instantiate(spell.spell.projectilePrefab, startWorldPos, Quaternion.identity);
            Animator projAnimator = projectile.GetComponent<Animator>();
            if (projAnimator != null && !string.IsNullOrEmpty(spell.spell.animationTriggerName))
            {
                projAnimator.SetTrigger(spell.spell.animationTriggerName);
            }

            PiercingLineProjectile piercingScript = projectile.GetComponent<PiercingLineProjectile>();
            if (piercingScript != null)
            {
                float totalDuration = aoeTiles.Count * deleypertayle;
                piercingScript.Initialize(startWorldPos, endWorldPos, totalDuration);
            }
            else
            {
                Vector3 dir = (endWorldPos - startWorldPos).normalized;
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                projectile.transform.rotation = Quaternion.Euler(0f, 0f, angle);

                float totalDuration = aoeTiles.Count * deleypertayle;
                Destroy(projectile, totalDuration);

                Debug.LogWarning("PiercingLineProjectile component not found! Add it to your projectile prefab for smooth movement.");
            }
        }
        else
        {
  
            Vector3 targetWorldPos = tilemap.GetCellCenterWorld(centerCell);
            projectile = Instantiate(spell.spell.projectilePrefab, targetWorldPos, Quaternion.identity);

            Animator projAnimator = projectile.GetComponent<Animator>();
            if (projAnimator != null && !string.IsNullOrEmpty(spell.spell.animationTriggerName))
            {
                projAnimator.SetTrigger(spell.spell.animationTriggerName);
            }

            Destroy(projectile, spell.spell.castTime);
        }
    }

    private List<Vector3Int> GetAoETiles(Vector3Int center, int radius, Vector3Int direction)
    {
        switch (shape)
        {
            case AoeShape.Line:
                return AoEShaper.GetLineStraight(center, radius, direction);
            case AoeShape.Cone:
                return AoEShaper.GetConeAoE(center, direction, radius);
            case AoeShape.Square:
                return AoEShaper.GetSquareAoE(center, radius);
            case AoeShape.Diamond:
                return AoEShaper.GetDiamondAoE(center, radius);
            case AoeShape.Circle:
                return AoEShaper.GetCircleAoE(center, radius);
            case AoeShape.Cross:
                return AoEShaper.GetCrossAoE(center, radius);
            default:
                return AoEShaper.GetSquareAoE(center, radius);
        }
    }

    private void ApplyEffectToTile(Vector3Int tile, Tilemap tilemap, SpellInstance spell,
        SpellEffectManager spm, HashSet<EnemyController> hitEnemies)
    {
        Vector3 worldPos = tilemap.GetCellCenterWorld(tile);
        Collider2D hit = Physics2D.OverlapPoint(worldPos, LayerMask.GetMask("Enemy"));

        if (hit != null)
        {
            EnemyController enemy = hit.GetComponent<EnemyController>();
            if (enemy != null)
            {
                if (hitEnemies.Contains(enemy))
                {
                    Debug.Log($"Enemy {enemy.name} already hit, skipping");
                    return;
                }

                hitEnemies.Add(enemy);

                float damage = spell.getDamage();
                enemy.TakeDamage(damage);
                var effect = spm.GetEffectFromElement(spell.spell.element);
                if (effect != null)
                {
                    enemy.instance.ApplyEffect(effect, 0, 0);
                }
                if (DamageNumberManager.Instance != null)
                {
                    DamageNumberManager.Instance.ShowDamage(damage, worldPos);
                }

                if (!sequenced && spell.spell.impactVFXPrefab != null)
                {
                    Instantiate(spell.spell.impactVFXPrefab, worldPos, Quaternion.identity);
                }

                Debug.Log($"AoE hit enemy at {tile}: {damage} damage");
            }
        }
    }

    public static IEnumerator ProcessTilesSequentially(List<Vector3Int> tiles, Tilemap tilemap,
        SpellInstance spell, SpellEffectManager spm, HashSet<EnemyController> hitEnemies,
        GameObject caster, Vector3Int centerCell, Vector3Int direction)
    {
        
        AoESpellBehavior behavior = spell.spell.behavior as AoESpellBehavior;
        if (behavior == null)
        {
            Debug.LogError("Behavior is not AoESpellBehavior!");
            yield break;
        }

        foreach (var tile in tiles)
        {
            behavior.ApplyEffectToTile(tile, tilemap, spell, spm, hitEnemies);
            if (spell.spell.impactVFXPrefab != null)
            {
                Vector3 worldPos = tilemap.GetCellCenterWorld(tile);
                Instantiate(spell.spell.impactVFXPrefab, worldPos, Quaternion.identity);
            }
            if (spell.spell.secondaryBehavior != null)
            {
                foreach (var secondary in spell.spell.secondaryBehavior)
                {
                    if (secondary != null)
                    {
                        secondary.Manifest(caster, tile, direction, tilemap, spell);
                    }
                }
            }
            yield return new WaitForSeconds(behavior.deleypertayle);
            
        }
        
    }
}