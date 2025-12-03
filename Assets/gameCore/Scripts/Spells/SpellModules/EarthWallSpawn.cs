using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "EarthWallSpawn", menuName = "Scriptable Objects/Spells/SecondaryEffects/EarthWallSpawn")]
public class EarthWallSpawn : SecondaryEffects
{
    public GameObject wallPrefb;     
    public EnemyDataSO wallData;
    public int knockbackDistance = 1;
    public override void Manifest(GameObject caster, Vector3Int? targetTile, Vector3Int dir, Tilemap tile, SpellInstance spell)
    {
        if (targetTile.HasValue)
        {
            Vector3 spawnPo = tile.GetCellCenterWorld(targetTile.Value);
            Collider2D hit = Physics2D.OverlapPoint(spawnPo, LayerMask.GetMask("Enemy"));
            Vector3Int playercell = tile.WorldToCell(caster.transform.position);
            if (hit != null && KnockbackManager.Instance != null)
            {
                KnockbackManager.Instance.ApplyKnockbackWithDelay(hit.gameObject, playercell, knockbackDistance, tile, 0.3f);
            }

            GameObject wall = Instantiate(wallPrefb, spawnPo, Quaternion.identity);
            var ctrl = wall.GetComponent<EnemyController>();
            if (ctrl != null && wallData != null)
            {
                ctrl.Setup(wallData, PlayerMovement.Instance?.transform, tile, null);
            }
            var swall = wall.GetComponent<SummonedWall>();
            if (swall != null)
            {
                swall.Initialize(swall.durationInEnemyTurns, tile);
            }
        }
        else 
        {
            Debug.LogWarning("EarthWallSpawn: Arise lmao");
        }
    }
     

    
}
