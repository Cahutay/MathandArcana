using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class KnockbackManager : MonoBehaviour
{
    public static KnockbackManager Instance { get; private set; }

    private float knockbackDuration = 0.4f;
    [SerializeField] private float arcHeight = 0.5f;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void ApplyKnockback(GameObject target, Vector3Int sourceCell, int pushDistance, Tilemap tilemap, bool applyToPlayer = false)
    {
        if (target == null || tilemap == null) return;

        var enemyController = target.GetComponent<EnemyController>();
        Vector3Int targetCell = tilemap.WorldToCell(target.transform.position);
        Vector3Int direction = targetCell - sourceCell;

        Debug.Log($"ApplyKnockback: Target at {targetCell}, Source at {sourceCell}, Direction: {direction}");

        Vector3Int knockbackCell = FindValidKnockbackCell(targetCell, direction, pushDistance, enemyController, tilemap);

        Debug.Log($"ApplyKnockback: Knockback cell found: {knockbackCell}, Target cell: {targetCell}");

        if (knockbackCell == targetCell)
        {
            Debug.Log($"ApplyKnockback: No valid destination found for {target.name}");
            return;
        }

        StartCoroutine(KnockbackAnimation(target, targetCell, knockbackCell, enemyController, tilemap));
    }

    public void ApplyKnockbackWithDelay(GameObject target, Vector3Int sourceCell, int pushDistance, Tilemap tilemap, float delay = 1f, bool applyToPlayer = false)
    {
        StartCoroutine(KnockbackDelay(target, sourceCell, pushDistance, tilemap, delay));
    }

    private IEnumerator KnockbackDelay(GameObject target, Vector3Int sourceCell, int pushDistance, Tilemap tilemap, float delay)
    {
        yield return new WaitForSeconds(delay);
        ApplyKnockback(target, sourceCell, pushDistance, tilemap);
    }

    private Vector3Int FindValidKnockbackCell(Vector3Int startCell, Vector3Int direction, int distance, EnemyController enemyCtrl, Tilemap tilemap)
    {
        Vector2 dirNorm = new Vector2(direction.x, direction.y).normalized;
        int dx = Mathf.RoundToInt(dirNorm.x);
        int dy = Mathf.RoundToInt(dirNorm.y);

        if (dx == 0 && dy == 0)
        {
            int rand = Random.Range(0, 4);
            switch (rand)
            {
                case 0: dx = 1; break;
                case 1: dx = -1; break;
                case 2: dy = 1; break;
                case 3: dy = -1; break;
            }
        }

        footsprint footprint = enemyCtrl?.enemyData.footprint.width > 0
            ? enemyCtrl.enemyData.footprint
            : new footsprint { width = 1, height = 1 };

        List<Vector3Int> candidates = new List<Vector3Int>();

        for (int dist = distance; dist > 0; dist--)
        {
            Vector3Int straight = startCell + new Vector3Int(dx * dist, dy * dist, 0);
            candidates.Add(straight);
        }

        for (int dist = distance; dist > 0; dist--)
        {
            Vector3Int mainTile = startCell + new Vector3Int(dx * dist, dy * dist, 0);
            int perpX = -dy;
            int perpY = dx;

            candidates.Add(mainTile + new Vector3Int(perpX, perpY, 0));
            candidates.Add(mainTile + new Vector3Int(-perpX, -perpY, 0));
        }

        foreach (var candidate in candidates)
        {
            if (IsValidKnockbackDestination(candidate, footprint, tilemap))
            {
                Debug.Log($"FindValidKnockbackCell: Found valid destination at {candidate}");
                return candidate;
            }
        }

        Debug.Log($"FindValidKnockbackCell: No valid destination found for {enemyCtrl?.gameObject.name ?? "Player"}");
        return startCell;
    }

    private bool IsValidKnockbackDestination(Vector3Int center, footsprint footprint, Tilemap tilemap)
    {
        foreach (var cell in footprint.getprints(center))
        {
            if (!tilemap.HasTile(cell))
                return false;

            TileInstance tile = TileManager.Instance.GetTileInstance(cell);
            if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                return false;

            if (tile.hasCharacter || tile.isReserved)
                return false;
        }
        return true;
    }

    private IEnumerator KnockbackAnimation(GameObject target, Vector3Int fromCell, Vector3Int toCell, EnemyController enemyCtrl, Tilemap tilemap)
    {
        footsprint footprint = enemyCtrl?.enemyData.footprint.width > 0
            ? enemyCtrl.enemyData.footprint
            : new footsprint { width = 1, height = 1 };

        foreach (var cell in footprint.getprints(toCell))
        {
            TileInstance tile = TileManager.Instance.GetTileInstance(cell);
            if (tile != null)
                tile.isReserved = true;
        }

        Vector3 startPos = target.transform.position;
        Vector3 endPos = tilemap.GetCellCenterWorld(toCell);
        float elapsed = 0f;

        while (elapsed < knockbackDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / knockbackDuration;

            Vector3 currentPos = Vector3.Lerp(startPos, endPos, t);

            float heightOffset = arcHeight * Mathf.Sin(t * Mathf.PI);
            currentPos.y += heightOffset;
            target.transform.position = currentPos;
            yield return null;
        }

        target.transform.position = endPos;

        foreach (var cell in footprint.getprints(fromCell))
        {
            TileInstance tile = TileManager.Instance.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = false;
                tile.isReserved = false;
            }
        }
        foreach (var cell in footprint.getprints(toCell))
        {
            TileInstance tile = TileManager.Instance.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = true;
                tile.isReserved = false;
            }
        }
    }
}