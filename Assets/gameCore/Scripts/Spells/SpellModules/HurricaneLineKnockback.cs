using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Tilemaps;
[CreateAssetMenu(fileName = "WhirlwindLineKnockback", menuName = "Scriptable Objects/Spells/SecondaryEffects/WhirlwindLineKnockback")]
public class HurricaneLineKnockback : SecondaryEffects
{
    public int knockbackDistance = 3;
    public float delayed = 0.3f;
    private Vector3Int dir;
    public override void Manifest(GameObject caster, Vector3Int? origin, Vector3Int direction, Tilemap tile, SpellInstance spell)
    {
        if (origin.HasValue)
        {
            Vector2 normalizedDirection = new Vector2(direction.x, direction.y).normalized;
            direction = new Vector3Int(
                Mathf.RoundToInt(normalizedDirection.x),
                Mathf.RoundToInt(normalizedDirection.y),
                0
            );

            List<Vector3Int> affectedTiles = GetAffectedTiles(origin.Value, spell, tile, direction);
            List<GameObject> enemiesToKnockback = new List<GameObject>();

            foreach (var tilePos in affectedTiles)
            {
                Vector3 worldPos = tile.GetCellCenterWorld(tilePos);
                Collider2D hit = Physics2D.OverlapPoint(worldPos, LayerMask.GetMask("Enemy"));

                if (hit != null)
                {
                    GameObject enemy = hit.gameObject;
                    if (!enemiesToKnockback.Contains(enemy))
                    {
                        enemiesToKnockback.Add(enemy);
                    }
                }
            }

            if (KnockbackManager.Instance != null)
            {
                for (int i = 0; i < enemiesToKnockback.Count; i++)
                {
                    float delay = i * delayed;
                    Vector3Int casterCell = tile.WorldToCell(caster.transform.position);
                    KnockbackManager.Instance.ApplyKnockbackWithDelay(
                        enemiesToKnockback[i],
                        casterCell,
                        knockbackDistance,
                        tile,
                        delay
                    );
                }
            }
        }
        else
        {
            Debug.LogWarning("HurricaneLineKnockback: womp");
        }
    }
    private List<Vector3Int> GetAffectedTiles(Vector3Int center, SpellInstance spell, Tilemap tilemap, Vector3Int dif)
    {
        int radius = spell.spell.AoELength;
        AoeShape shape = spell.spell.aoeShape;

        switch (shape)
        {
            case AoeShape.Line:
                return AoEShaper.GetLineStraight(center, radius, dif); // Use true direction
            case AoeShape.Square:
                return AoEShaper.GetSquareAoE(center, radius);
            case AoeShape.Diamond:
                return AoEShaper.GetDiamondAoE(center, radius);
            case AoeShape.Circle:
                return AoEShaper.GetCircleAoE(center, radius);
            case AoeShape.Cross:
                return AoEShaper.GetCrossAoE(center, radius);
            default:
                return new List<Vector3Int> { center };
        }
    }
}
