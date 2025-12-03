using UnityEngine;
using System.Collections;
using UnityEngine.Tilemaps;

public class Projectile : MonoBehaviour
{
    private SpellEffectManager spellEffectManager;
    private GameObject Origin;
    private Vector3 target;
    private float damage;
    private GameObject impactVFX;
    private float speeds;
    private SpellInstance spellInstance;
    [SerializeField] private LayerMask hitMask;
    Tilemap tilemape;
    Vector3 impactPosition;
    [Tooltip("90 if down, -90 if up.")]
    [SerializeField] private float rotationOffset = 0f;
    private Vector3Int dir;

    public void Launch(GameObject origin, Vector3 targetPosition, SpellInstance spell, float speed, Tilemap tilemap, SpellEffectManager spm)
    {
        Origin = origin;
        spellEffectManager = spm;
        speeds = speed;
        target = targetPosition;
        spellInstance = spell;
        damage = spellInstance.getDamage();
        impactVFX = spellInstance.spell.impactVFXPrefab;
        tilemape = tilemap;
        Vector3 direction = (target - transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);
        dir = new Vector3Int((int)direction.x, (int)direction.y, 0);
        StartCoroutine(MoveToTarget());
    }

    private IEnumerator MoveToTarget()
    {
        while (Vector3.Distance(transform.position, target) > 0.1f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, speeds * Time.deltaTime);

            Collider2D hit = Physics2D.OverlapCircle(transform.position, 0.2f, hitMask);
            Collider2D tilereached = Physics2D.OverlapPoint(transform.position, LayerMask.GetMask("WallTiles"));
            if (hit != null)
            {
                var enemy = hit.GetComponent<EnemyController>();
                var dummy = hit.GetComponent<DummyCtrl>();

                if (tilereached != null)
                {
                    impactPosition = tilemape.GetCellCenterWorld(tilemape.WorldToCell(transform.position));
                    Vector3Int impactCellPos = tilemape.WorldToCell(transform.position);
                    Vector3Int hitCellPos = tilemape.WorldToCell(hit.transform.position);
                    Vector3 hitCell = tilemape.GetCellCenterWorld(hitCellPos);

                    foreach (var sEffect in spellInstance.spell.secondaryBehavior)
                    {
                        sEffect.Manifest(Origin, impactCellPos, dir, tilemape, spellInstance);
                    }

                    if (impactVFX != null)
                        Instantiate(impactVFX, impactPosition, Quaternion.identity);

                    Destroy(gameObject);
                    yield break;
                }

                if (enemy != null)
                {
                    Vector3Int hitCellPos = tilemape.WorldToCell(hit.transform.position);
                    Vector3 hitCell = tilemape.GetCellCenterWorld(hitCellPos);

                    // ELEMENTAL DAMAGE CALCULATION
                    float baseDamage = damage;
                    float finalDamage = ElementalSystem.CalculateDamage(
                        baseDamage,
                        spellInstance.spell.element,
                        enemy.enemyData.enemyElement,
                        enemy.enemyData.isNeutralElement
                    );

                    // Call secondary effects BEFORE dealing damage
                    foreach (var sEffect in spellInstance.spell.secondaryBehavior)
                    {
                        if (sEffect is LightningChain)
                        {
                            sEffect.Manifest(Origin, hitCellPos, dir, tilemape, spellInstance, enemy);
                        }
                        else
                        {
                            sEffect.Manifest(Origin, hitCellPos, dir, tilemape, spellInstance);
                        }
                    }

                    // Apply final damage with elemental bonus
                    enemy.TakeDamage(finalDamage);

                    if (DamageNumberManager.Instance != null)
                    {
                        DamageNumberManager.Instance.ShowDamage(finalDamage, hitCell);
                    }

                    // Apply status effect
                    var effect = spellEffectManager.GetEffectFromElement(spellInstance.spell.element);
                    Debug.Log($"Applying effect to {enemy.gameObject.name}. Spell element: {spellInstance.spell.element}, Effect found: {effect?.name ?? "NULL"}");
                    if (effect != null)
                    {
                        Debug.Log($"Applying effect {effect.type} to enemy {enemy.gameObject.name}");
                        enemy.instance.ApplyEffect(effect, 0, 0);
                    }
                    else
                    {
                        Debug.LogWarning($"No effect found for element {spellInstance.spell.element}!");
                    }

                    if (impactVFX != null)
                        Instantiate(impactVFX, hitCell, Quaternion.identity);

                    Destroy(gameObject);
                    yield break;
                }

                if (dummy != null)
                {
                    Vector3Int hitCellPos = tilemape.WorldToCell(hit.transform.position);
                    Vector3 hitCell = tilemape.GetCellCenterWorld(hitCellPos);

                    dummy.TakeDmg(damage, hitCellPos);

                    if (DamageNumberManager.Instance != null)
                    {
                        DamageNumberManager.Instance.ShowDamage(damage, hitCell);
                    }

                    if (impactVFX != null)
                        Instantiate(impactVFX, hitCell, Quaternion.identity);

                    Destroy(gameObject);
                    yield break;
                }
            }

            yield return null;
        }

        transform.position = target;
        impactPosition = tilemape.GetCellCenterWorld(tilemape.WorldToCell(target));
        foreach (var sEffect in spellInstance.spell.secondaryBehavior)
        {
            sEffect.Manifest(Origin, null, dir, tilemape, spellInstance);
        }

        if (impactVFX != null)
            Instantiate(impactVFX, impactPosition, Quaternion.identity);

        Destroy(gameObject);
        yield return null;
    }
}