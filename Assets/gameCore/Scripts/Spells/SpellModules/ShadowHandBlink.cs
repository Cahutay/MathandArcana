using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "ShadowHandBlink", menuName = "Scriptable Objects/Spells/SecondaryEffects/ShadowHandBlink")]
public class ShadowHandBlink : SecondaryEffects
{
    public override void Manifest(GameObject caster, Vector3Int? targetTile,Vector3Int dir, Tilemap tile, SpellInstance spell)
    {
        if (!targetTile.HasValue)
        {
            Debug.LogWarning("ShadowHandBlink: No target tile provided.");
            return;
        }
        Tilemap mainTilemap = TileManager.Instance.MainTilemap;
        if (mainTilemap == null)
        {
            Debug.LogError("ShadowHandBlink: MainTilemap is null!");
            return;
        }

        Vector3Int origin = mainTilemap.WorldToCell(caster.transform.position);

        Vector3Int referenceTile = targetTile.Value;
        if (!mainTilemap.HasTile(targetTile.Value))
        {
            Vector3Int initialDiff = targetTile.Value - origin;
            int initialDirX = initialDiff.x != 0 ? (int)Mathf.Sign(initialDiff.x) : 0;
            int initialDirY = initialDiff.y != 0 ? (int)Mathf.Sign(initialDiff.y) : 0;
            referenceTile = FindNearestGroundTile(targetTile.Value, mainTilemap, initialDirX, initialDirY, 5);
            if (referenceTile == targetTile)
            {
                Debug.LogWarning($"ShadowHandBlink: Could not find nearby ground tile for position {targetTile}");
                return;
            }
            Debug.Log($"ShadowHandBlink: Using fallback ground tile at {referenceTile} (original: {targetTile})");
        }

        Vector3Int diff = referenceTile - origin;

        int dirX = diff.x != 0 ? (int)Mathf.Sign(diff.x) : 0;
        int dirY = diff.y != 0 ? (int)Mathf.Sign(diff.y) : 0;
        if (dirX == 0 && dirY == 0)
        {
            Debug.LogWarning("ShadowHandBlink: No valid direction from caster to target tile.");
            return;
        }

        // start a short coroutine that will try to find the spawned projectile instance and flip it
        if (spell != null && spell.spell != null && spell.spell.projectilePrefab != null)
        {
            StartFlipAfterSpawn(caster, spell.spell.projectilePrefab.name, dirX, dirY);
        }

        // Calculate opposite direction (behind the wall)
        int oppositeX = -dirX;
        int oppositeY = -dirY;

        List<Vector3Int> candidates = new List<Vector3Int>();

        Vector3Int mainTarget = referenceTile + new Vector3Int(oppositeX, oppositeY, 0);
        candidates.Add(mainTarget);

        List<Vector3Int> perpendicularOffsets = new List<Vector3Int>();

        if (dirX != 0 && dirY == 0)
        {
            perpendicularOffsets.Add(new Vector3Int(0, 1, 0));
            perpendicularOffsets.Add(new Vector3Int(0, -1, 0));
        }
        else if (dirX == 0 && dirY != 0)
        {
            perpendicularOffsets.Add(new Vector3Int(1, 0, 0));
            perpendicularOffsets.Add(new Vector3Int(-1, 0, 0));
        }
        else
        {
            perpendicularOffsets.Add(new Vector3Int(dirX, -dirY, 0));
            perpendicularOffsets.Add(new Vector3Int(-dirX, dirY, 0));
        }

        foreach (var perp in perpendicularOffsets)
        {
            Vector3Int adjacentTile = referenceTile + new Vector3Int(oppositeX, oppositeY, 0) + perp;
            candidates.Add(adjacentTile);
        }

        List<Vector3Int> validTiles = new List<Vector3Int>();
        foreach (var cell in candidates)
        {
            if (IsTileWalkable(cell, mainTilemap))
            {
                validTiles.Add(cell);
                Debug.Log($"ShadowHandBlink: Tile {cell} is walkable");
            }
            else
            {
                Debug.Log($"ShadowHandBlink: Tile {cell} is not walkable");
            }
        }

        if (validTiles.Count > 0)
        {
            Vector3Int chosenCell;
            if (validTiles.Contains(mainTarget))
            {
                chosenCell = mainTarget;
            }
            else
            {
                chosenCell = validTiles[0];
            }

            Vector3 teleportPos = mainTilemap.GetCellCenterWorld(chosenCell);
            caster.transform.position = teleportPos;

            Debug.Log($"ShadowHandBlink: Teleported {caster.name} to {chosenCell} (from hit at {targetTile})");
        }
        else
        {
            Debug.Log($"ShadowHandBlink: Teleport failed - no valid tiles behind wall at {targetTile}");
        }
    }

    // start coroutine on a tiny runner attached to caster 
    private void StartFlipAfterSpawn(GameObject caster, string prefabName, int dirX, int dirY)
    {
        if (caster == null) return;
        // attach a short-lived runner to start the coroutine
        CoroutineRunner runner = caster.AddComponent<CoroutineRunner>();
        runner.StartAndForget(FlipRecentlySpawnedProjectileCoroutine(prefabName, caster.transform.position, dirX, dirY));
    }

    // Coroutine enumerator that waits a frame or two, then looks for the spawned projectile and flips it
    private IEnumerator FlipRecentlySpawnedProjectileCoroutine(string prefabName, Vector3 casterPos, int dirX, int dirY)
    {
        // wait 1 frame for spawn; if spawn happens slightly later, increase to yield return null twice
        yield return null;

        // find candidate projectiles (use Projectile component if available)
        Projectile[] allProj = GameObject.FindObjectsOfType<Projectile>();
        GameObject best = null;
        float bestDist = float.MaxValue;
        string nameCheck = prefabName;

        foreach (var p in allProj)
        {
            if (p == null || p.gameObject == null) continue;

            string goName = p.gameObject.name;
            // instances often are named "PrefabName(Clone)" or similar; check contains
            if (!goName.Contains(nameCheck)) continue;

            float d = Vector3.Distance(p.transform.position, casterPos);
            if (d < bestDist)
            {
                bestDist = d;
                best = p.gameObject;
            }
        }

        // fallback: if no Projectile components or no match, try matching by GameObject name
        if (best == null)
        {
            GameObject[] allGOs = GameObject.FindObjectsOfType<GameObject>();
            foreach (var go in allGOs)
            {
                if (go == null) continue;
                if (!go.name.Contains(prefabName)) continue;
                float d = Vector3.Distance(go.transform.position, casterPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = go;
                }
            }
        }

        if (best != null)
        {
            ApplyFlipToInstance(best, dirX, dirY);
            Debug.Log($"ShadowHandBlink: Flipped spawned projectile instance '{best.name}' (dirX={dirX}, dirY={dirY})");
        }
        else
        {
            Debug.LogWarning("ShadowHandBlink: Could not find spawned projectile instance to flip.");
        }
    }

    // Apply flip safely to an instance
    private void ApplyFlipToInstance(GameObject instance, int dirX, int dirY)
    {
        if (instance == null) return;

        SpriteRenderer sr = instance.GetComponent<SpriteRenderer>();
        if (sr == null) sr = instance.GetComponentInChildren<SpriteRenderer>();

        if (sr != null)
        {
            sr.flipX = dirX < 0;
            sr.flipY = dirY < 0;
            return;
        }

        // fallback to localScale change
        Vector3 ls = instance.transform.localScale;
        if (dirX < 0) ls.x = -Mathf.Abs(ls.x);
        else if (dirX > 0) ls.x = Mathf.Abs(ls.x);
        if (dirY < 0) ls.y = -Mathf.Abs(ls.y);
        else if (dirY > 0) ls.y = Mathf.Abs(ls.y);
        instance.transform.localScale = ls;
    }

    // A tiny MonoBehaviour to run the coroutine on the caster and auto-destroy itself.
    private class CoroutineRunner : MonoBehaviour
    {
        public void StartAndForget(IEnumerator coro)
        {
            StartCoroutine(RunAndCleanup(coro));
        }

        private IEnumerator RunAndCleanup(IEnumerator coro)
        {
            yield return StartCoroutine(coro);
            Destroy(this); // remove runner component
        }
    }
    private Vector3Int FindNearestGroundTile(Vector3Int startCell, Tilemap mainTilemap, int preferredDirX, int preferredDirY, int searchRadius)
    {
        if (preferredDirX != 0 || preferredDirY != 0)
        {
            Vector3Int[] priorityChecks = new Vector3Int[]
            {
                startCell + new Vector3Int(preferredDirX, preferredDirY, 0),
                startCell + new Vector3Int(-preferredDirX, -preferredDirY, 0),
                startCell + new Vector3Int(preferredDirX, 0, 0),
                startCell + new Vector3Int(0, preferredDirY, 0),
            };

            foreach (var checkCell in priorityChecks)
            {
                if (mainTilemap.HasTile(checkCell))
                {
                    return checkCell;
                }
            }
        }

        for (int radius = 1; radius <= searchRadius; radius++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (Mathf.Abs(x) == radius || Mathf.Abs(y) == radius)
                    {
                        Vector3Int checkCell = startCell + new Vector3Int(x, y, 0);
                        if (mainTilemap.HasTile(checkCell))
                        {
                            return checkCell;
                        }
                    }
                }
            }
        }

        return startCell;
    }

    private bool IsTileWalkable(Vector3Int cell, Tilemap tilemap)
    {
        if (!tilemap.HasTile(cell))
        {
            return false;
        }

        TileInstance tile = TileManager.Instance.GetTileInstance(cell);
        if (tile == null)
        {
            return false;
        }

        if (!tile.tileData.isWalkable)
        {
            return false;
        }

        if (tile.hasCharacter || tile.hasSpawnedObj)
        {
            return false;
        }

        Vector3 worldPos = tilemap.GetCellCenterWorld(cell);
        Collider2D hit = Physics2D.OverlapPoint(worldPos, LayerMask.GetMask("Enemy", "Player"));
        if (hit != null)
        {
            return false;
        }

        return true;
    }
}
