using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections;

[RequireComponent(typeof(EnemyController))]
public class SummonedWall : MonoBehaviour
{
    public int durationInEnemyTurns = 3;

    private int remainingTurns;
    private Tilemap tilemap;
    private Vector3Int cellPos;
    private bool markedTile = false;
    private EnemyController enemyController;
    private Animator anim;

    private void Awake()
    {
        remainingTurns = durationInEnemyTurns;
        enemyController = GetComponent<EnemyController>();
        anim = GetComponent<Animator>();
    }

    public void Initialize(int duration, Tilemap tilemapRef = null)
    {
        durationInEnemyTurns = Mathf.Max(0, duration);
        remainingTurns = durationInEnemyTurns;
        tilemap = tilemapRef ?? enemyController?.tilemap ?? TileManager.Instance?.MainTilemap;
        AlignToTile();
        MarkTile(true);
    }

    private void Start()
    {
        if (tilemap == null)
            tilemap = enemyController?.tilemap ?? TileManager.Instance?.MainTilemap;

        AlignToTile();
        MarkTile(true);
    }

    public void OnEnemyTurn()
    {
        remainingTurns--;
        Debug.Log($"[WALL] {gameObject.name} turn tick: {remainingTurns} turns remaining");

        if (remainingTurns <= 0)
        {
            Debug.Log($"[WALL] {gameObject.name} duration expired, destroying");
            StartCoroutine(PlayDeathAndDestroy());
        }
    }

    public void AlignToTile()
    {
        if (tilemap == null) return;
        cellPos = tilemap.WorldToCell(transform.position);
        transform.position = tilemap.GetCellCenterWorld(cellPos);
    }

    private void MarkTile(bool value)
    {
        if (TileManager.Instance == null)
        {
            Debug.LogWarning("[WALL] TileManager is null, cannot mark tile");
            return;
        }

        if (enemyController != null && enemyController.enemyData != null)
        {
            var fp = enemyController.enemyData.footprint.width > 0
                ? enemyController.enemyData.footprint
                : new footsprint { width = 1, height = 1 };

            foreach (var c in fp.getprints(cellPos))
            {
                var ti = TileManager.Instance.GetTileInstance(c);
                if (ti != null)
                {
                    ti.hasSpawnedObj = value;
                    ti.hasCharacter = value; // CRITICAL: Also mark as hasCharacter to block movement
                    Debug.Log($"[WALL] Marked tile {c} - hasSpawnedObj: {value}, hasCharacter: {value}");
                }
            }
        }
        else
        {
            var ti = TileManager.Instance.GetTileInstance(cellPos);
            if (ti != null)
            {
                ti.hasSpawnedObj = value;
                ti.hasCharacter = value; // CRITICAL: Also mark as hasCharacter to block movement
                Debug.Log($"[WALL] Marked tile {cellPos} - hasSpawnedObj: {value}, hasCharacter: {value}");
            }
        }

        markedTile = value;
    }

    private IEnumerator PlayDeathAndDestroy()
    {
        Debug.Log($"[WALL] {gameObject.name} playing death animation");

        // Clear tile markers BEFORE destruction animation
        MarkTile(false);

        if (anim != null)
        {
            anim.SetTrigger("dest");
            yield return new WaitForSeconds(0.60f);
        }

        Debug.Log($"[WALL] {gameObject.name} destroyed");
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (markedTile)
        {
            Debug.Log($"[WALL] {gameObject.name} OnDestroy - clearing tile markers");
            MarkTile(false);
        }
    }
}