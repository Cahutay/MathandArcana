using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;


[CreateAssetMenu(fileName = "LightningChain", menuName = "Scriptable Objects/Spells/SecondaryEffects/LightningChain")]
public class LightningChain : SecondaryEffects
{
    public int radius = 2;
    public int chaincnt = 3;
    public GameObject lightningPrefab;
    
    public override void Manifest(GameObject caster, Vector3Int? targetTile,Vector3Int dir, Tilemap tile, SpellInstance spell)
    {
        // Try to find enemy at target tile
        Manifest(caster, targetTile, dir, tile, spell, null);
    }
    
    public override void Manifest(GameObject caster, Vector3Int? targetTile, Vector3Int dir, Tilemap tile, SpellInstance spell, EnemyController hitEnemy)
    {
        EnemyController firstEnemy = null;
        
        // If enemy reference was provided, use it (this happens before enemy is destroyed)
        if (hitEnemy != null && hitEnemy.gameObject != null)
        {
            firstEnemy = hitEnemy;
            Debug.Log($"LightningChain: Using provided enemy reference: {firstEnemy.gameObject.name}");
        }
        else if (targetTile.HasValue)
        {
            // Otherwise, try to find enemy at target tile
            Vector3 worldPos = tile.GetCellCenterWorld(targetTile.Value);
            // Use OverlapCircle with a small radius for more reliable enemy detection
            Collider2D initialHit = Physics2D.OverlapCircle(worldPos, 0.5f, LayerMask.GetMask("Enemy"));
            if(initialHit != null)
            {
                firstEnemy = initialHit.GetComponent<EnemyController>();
                if (firstEnemy == null)
                {
                    Debug.LogWarning($"LightningChain: Found collider at {worldPos} but no EnemyController component");
                }
            }
            else
            {
                Debug.LogWarning($"LightningChain: No enemy found at tile {targetTile.Value} (world pos: {worldPos})");
            }
        }
        
        if (firstEnemy != null && firstEnemy.gameObject != null)
        {
            Debug.Log($"LightningChain: Starting chain from {firstEnemy.gameObject.name}");
            MonoBehaviour mb = caster?.GetComponent<MonoBehaviour>() ?? firstEnemy;
            mb.StartCoroutine(ChainLightningSequence(firstEnemy, tile, spell));
        }
        else if (targetTile == null)
        {
            Debug.LogWarning("LightningChain: No target tile provided and no enemy reference");
        }
    }

    private IEnumerator ChainLightningSequence(EnemyController firstTarget, Tilemap tilemap, SpellInstance spell)
    {
        HashSet<EnemyController> hitEnemies = new HashSet<EnemyController>();
        EnemyController currentTarget = firstTarget;
        float currentDamage = spell.getDamage();

        for (int chain = 0; chain < chaincnt; chain++)
        {
            // Check if current target is still valid (not destroyed)
            if (currentTarget == null || currentTarget.gameObject == null) 
            {
                Debug.Log($"Chain ended: Target destroyed (Total chains: {chain})");
                break;
            }
            
            hitEnemies.Add(currentTarget);
            float damage = currentDamage * Mathf.Pow(0.5f, chain);
            currentTarget.TakeDamage(damage);
            if (DamageNumberManager.Instance != null)
            {
                DamageNumberManager.Instance.ShowDamage(damage, currentTarget.transform.position);
            }
            Debug.Log($"Chain {chain + 1}/{chaincnt}: Hit {currentTarget.gameObject.name} for {damage:F1} damage");

            Vector3Int currentTile = getCenter(currentTarget, tilemap);
            EnemyController nextTarget = toCloseEnemy(currentTile, radius, tilemap, hitEnemies);
            if (nextTarget != null && lightningPrefab != null && currentTarget != null && currentTarget.gameObject != null)
            {
                SpawnChainVFX(currentTarget.transform.position, nextTarget.transform.position);
            }
            yield return new WaitForSeconds(0.05f);
            currentTarget = nextTarget;
            if (currentTarget == null)
            {
                Debug.Log($"Chain ended: No more valid targets (Total chains: {chain + 1})");
                break;
            }
        }
    }

    private void SpawnChainVFX(Vector3 fromPos, Vector3 toPos)
    {
        if (lightningPrefab == null) return;
        Vector3 midPoint = (fromPos + toPos) / 2f;
        GameObject vfx = Instantiate(lightningPrefab, midPoint, Quaternion.identity);
        Vector3 direction = toPos - fromPos;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        vfx.transform.rotation = Quaternion.Euler(0, 0, angle);
        float distance = Vector3.Distance(fromPos, toPos);
        vfx.transform.localScale = new Vector3(distance, 1f, 1f);
        Destroy(vfx, 0.5f);
    }


    public static List<EnemyController> checkTargets(Vector3Int centerTarg, int radi, Tilemap t, HashSet<EnemyController> excluded = null)
    { 
        HashSet<EnemyController> foundEnemies = new HashSet<EnemyController>();
        


        List<Vector3Int> tiles = new List<Vector3Int>();
        for (int x = -radi; x <= radi;x++)
        {
            for(int y = -radi; y <= radi;y++)
            {
                Vector3Int tile = centerTarg + new Vector3Int(x,y,0);
                tiles.Add(tile);
            }
        }
        foreach (var tiled in tiles)
        {
            if(tiled == centerTarg) continue;
            Vector3 targ = t.GetCellCenterWorld(tiled);
            // Use OverlapCircle with a small radius for more reliable enemy detection
            Collider2D hit = Physics2D.OverlapCircle(targ, 0.5f, LayerMask.GetMask("Enemy"));
            if(hit != null)
            {
                EnemyController enemy = hit.GetComponent<EnemyController>();
                if(enemy != null && (excluded== null || !excluded.Contains(enemy)))
                {
                    foundEnemies.Add(enemy);
                    
                }
            }
        }
        return new List<EnemyController>(foundEnemies);
    }
    public static EnemyController toCloseEnemy(Vector3Int from, int radi, Tilemap t, HashSet<EnemyController> excludeEnemies = null ) 
    { 
        List<EnemyController> enemis = checkTargets(from, radi, t, excludeEnemies);
        if(enemis.Count == 0) return null;

        EnemyController closest = null;
        float closestDistance = float.MaxValue;
        Vector3 fromWorldPos = t.GetCellCenterWorld(from);

        foreach (var enemy in enemis)
        {
            float distance = Vector3.Distance(fromWorldPos, enemy.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = enemy;
            }
        }

        return closest;

    }
    public static Vector3Int getCenter(EnemyController enemy, Tilemap tilemap)
    {
        if (enemy == null || tilemap == null) return Vector3Int.zero;
        return tilemap.WorldToCell(enemy.transform.position);
    }


}
