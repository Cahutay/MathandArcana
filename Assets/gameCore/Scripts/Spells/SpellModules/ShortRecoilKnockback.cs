using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu (fileName = "ShortRecoilKnockback", menuName = "Scriptable Objects/Spells/SecondaryEffects/ShortRecoilKnockback")]
public class ShortRecoilKnockback : SecondaryEffects
{
    public int enemyKnockbackDistance = 2;
    public int selfKnockbackDistance = 1;
    public override void Manifest(GameObject caster, Vector3Int? targetTile, Vector3Int dir, Tilemap tile, SpellInstance spell)
    {
        Vector3Int origin = tile.WorldToCell(caster.transform.position);
        Vector3Int recoilDir = -dir;
        Vector3Int recoiltile = origin + recoilDir * selfKnockbackDistance;

        TileInstance tayl = TileManager.Instance.GetTileInstance(recoiltile);
        if (targetTile.HasValue)
        {
            Collider2D hit = Physics2D.OverlapPoint(tile.GetCellCenterWorld(targetTile.Value), LayerMask.GetMask("Enemy"));
            if (tile.HasTile(recoiltile) && KnockbackManager.Instance != null)
            {
                if (tayl.tileData.isWalkable && !tayl.hasCharacter)
                {
                   
                    Vector3Int knockbackSource = origin + dir * selfKnockbackDistance;
                    KnockbackManager.Instance.ApplyKnockback(caster, knockbackSource, selfKnockbackDistance, tile, true);
                }
            }
            if (hit != null && KnockbackManager.Instance != null)
            {
                if (hit.CompareTag("Smol"))
                {
                    KnockbackManager.Instance.ApplyKnockback(hit.gameObject, origin, enemyKnockbackDistance, tile, false);
                }
                else if(hit.CompareTag("BIG"))
                {
                    Debug.Log($"{hit.name} he's soooooooooooooooooo big!!! <3 <3");
                }

            }
        }
        else 
        {
            if (tile.HasTile(recoiltile) && KnockbackManager.Instance != null)
            {
                if (tayl.tileData.isWalkable && !tayl.hasCharacter)
                {
                    Vector3Int knockbackSource = origin + dir * selfKnockbackDistance;
                    KnockbackManager.Instance.ApplyKnockback(caster, knockbackSource, selfKnockbackDistance, tile, true);
                }
            }

        }
    }
}
