using UnityEngine;
using System.Collections;
using UnityEngine.Tilemaps;

public class SingleTile : MonoBehaviour
{
    private Vector3 target;
    private float damage;
    private GameObject impactVFX;
    private float speeds;
    [SerializeField] private LayerMask hitMask;
    private SpellEffectManager spellEffectManager;
    private SpellInstance spellInstance;
    Tilemap tilemapd;
    private Vector3Int dont;

    public void invokeCast(Vector3 targetPosistion, SpellInstance spell, Tilemap tilemap, SpellEffectManager spm)
    {
        target = targetPosistion;
        spellInstance = spell;
        damage = spellInstance.getDamage();
        impactVFX = spellInstance.spell.impactVFXPrefab;
        speeds = spellInstance.spell.castTime;
        tilemapd = tilemap;
        spellEffectManager = spm;
        StartCoroutine(animateCast());
    }

    public IEnumerator animateCast()
    {
        Collider2D hit = Physics2D.OverlapPoint(target, hitMask);
        Vector3 impactPosiiton = target;
        Vector3Int targetCell = tilemapd.WorldToCell(target);

        if (hit != null)
        {
            impactPosiiton = hit.transform.position;
            var enemy = hit.GetComponent<EnemyController>();

            if (enemy != null)
            {
                // ELEMENTAL DAMAGE CALCULATION
                float baseDamage = damage;
                float finalDamage = ElementalSystem.CalculateDamage(
                    baseDamage,
                    spellInstance.spell.element,
                    enemy.enemyData.enemyElement,
                    enemy.enemyData.isNeutralElement
                );

                // Apply status effect
                var effect = spellEffectManager.GetEffectFromElement(spellInstance.spell.element);
                Debug.Log($"SingleTile: Applying effect to {enemy.gameObject.name}. Spell element: {spellInstance.spell.element}, Effect found: {effect?.name ?? "NULL"}");
                if (effect != null)
                {
                    Debug.Log($"SingleTile: Applying effect {effect.type} to enemy {enemy.gameObject.name}");
                    enemy.instance.ApplyEffect(effect, 0, 0);
                }
                else
                {
                    Debug.LogWarning($"SingleTile: No effect found for element {spellInstance.spell.element}!");
                }

                // Call secondary effects BEFORE dealing damage
                foreach (var sEffect in spellInstance.spell.secondaryBehavior)
                {
                    if (sEffect != null)
                    {
                        if (sEffect is LightningChain)
                        {
                            sEffect.Manifest(PlayerMovement.Instance?.gameObject, targetCell, dont, tilemapd, spellInstance, enemy);
                        }
                        else
                        {
                            sEffect.Manifest(PlayerMovement.Instance?.gameObject, targetCell, dont, tilemapd, spellInstance);
                        }
                    }
                }

                // Apply final damage with elemental bonus
                enemy.TakeDamage(finalDamage);

                Vector3Int cellPos = tilemapd.WorldToCell(impactPosiiton);
                Vector3 cellCenter = tilemapd.GetCellCenterWorld(cellPos);
                if (DamageNumberManager.Instance != null)
                {
                    DamageNumberManager.Instance.ShowDamage(finalDamage, cellCenter);
                }

                if (impactVFX != null)
                    Instantiate(impactVFX, impactPosiiton, Quaternion.identity);

                yield return new WaitForSeconds(speeds);
                Destroy(gameObject);
                yield break;
            }
        }

        TileInstance tile = TileManager.Instance.GetTileInstance(targetCell);

        if (tile != null && !tile.hasCharacter && !tile.hasSpawnedObj)
        {
            Debug.Log($"SingleTile: Spawning secondary effects at {targetCell}");
            foreach (var sEffect in spellInstance.spell.secondaryBehavior)
            {
                if (sEffect != null)
                {
                    sEffect.Manifest(PlayerMovement.Instance?.gameObject, targetCell, dont, tilemapd, spellInstance);
                }
            }
        }
        else
        {
            Debug.Log($"SingleTile: Cannot spawn - tile has character ({tile?.hasCharacter}) or spawned obj ({tile?.hasSpawnedObj})");
        }

        if (impactVFX != null)
            Instantiate(impactVFX, impactPosiiton, Quaternion.identity);

        Debug.DrawLine(impactPosiiton, impactPosiiton + Vector3.up * 0.5f, Color.red, 2f);
        yield return new WaitForSeconds(speeds);
        Destroy(gameObject);
        yield return null;
    }
}