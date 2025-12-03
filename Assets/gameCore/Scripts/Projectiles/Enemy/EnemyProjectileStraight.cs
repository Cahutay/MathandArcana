using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class EnemyProjectileStraight : MonoBehaviour
{
    private GameObject target;
    private float speed;
    private System.Action<GameObject> onHit;
    private Vector3 direction;
    private Vector3 startPos;
    private List<Vector3Int> projectilePath;
    private Tilemap tilemap;
    private bool checkObstacles;
    private bool checkSummonedWalls;
    private int currentPathIndex = 0;
    private bool hasImpacted = false;
    private bool useDirectMovement = false;
    private Vector3 targetWorldPosition;
    private System.Action<Vector3> onImpactAtPosition;
    [SerializeField] private float spriteFacingOffset = 180f;

    public void Initialize(GameObject target, GameObject origin, float speed, System.Action<GameObject> onHit)
    {
        this.target = target;
        this.speed = speed;
        this.onHit = onHit;
        this.startPos = origin.transform.position;

        direction = (target.transform.position - origin.transform.position).normalized;
        roate(direction);
    }

    public void InitializeDirect(Vector3 impactWorldPosition, GameObject origin, float speed,
        System.Action<Vector3> impactCallback)
    {
        this.targetWorldPosition = impactWorldPosition;
        this.speed = speed;
        this.onImpactAtPosition = impactCallback;
        this.startPos = origin.transform.position;
        this.useDirectMovement = true;
        this.hasImpacted = false;

        direction = (impactWorldPosition - origin.transform.position).normalized;
        roate(direction);
    }

    private void Update()
    {
        if (hasImpacted) return;

        if (useDirectMovement)
        {
            DirectMovement();
            return;
        }

        if (projectilePath == null || tilemap == null)
        {
            SimpleMovement();
            return;
        }
        CollisionMovement();
    }

    private void DirectMovement()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetWorldPosition, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetWorldPosition) < 0.1f)
        {
            ImpactDirect();
        }
    }

    private void SimpleMovement()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target.transform.position) < 0.1f)
        {
            Impact(target);
        }
    }

    private void CollisionMovement()
    {
        if (projectilePath.Count == 0)
        {
            Destroy(gameObject);
            return;
        }
        Vector3Int targetCell = projectilePath[Mathf.Min(currentPathIndex, projectilePath.Count - 1)];
        Vector3 targetWorldPos = tilemap.GetCellCenterWorld(targetCell);

        transform.position = Vector3.MoveTowards(transform.position, targetWorldPos, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetWorldPos) < 0.1f)
        {
            if (CheckCollisionAtCell(targetCell))
            {
                ImpactAtPosition(targetWorldPos);
                return;
            }

            Collider2D hit = Physics2D.OverlapPoint(targetWorldPos, LayerMask.GetMask("Player"));
            if (hit != null && hit.gameObject == target)
            {
                Impact(target);
                return;
            }

            currentPathIndex++;

            if (currentPathIndex >= projectilePath.Count)
            {
                ImpactAtPosition(targetWorldPos);
            }
        }
    }

    private bool CheckCollisionAtCell(Vector3Int cell)
    {
        if (!checkObstacles && !checkSummonedWalls) return false;

        TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
        if (tile == null) return true;

        if (checkObstacles && (tile.tileData == null || !tile.tileData.isWalkable))
        {
            Debug.Log($"[PROJECTILE] Hit obstacle at {cell}");
            return true;
        }

        if (checkSummonedWalls && tile.hasSpawnedObj)
        {
            Debug.Log($"[PROJECTILE] Hit summoned wall at {cell}");

            Vector3 worldPos = tilemap.GetCellCenterWorld(cell);
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            foreach (var hit in hits)
            {
                var wall = hit.GetComponent<SummonedWall>();
                if (wall != null)
                {
                    var enemyController = wall.GetComponent<EnemyController>();
                    if (enemyController != null)
                    {
                        enemyController.TakeDamage(1);
                        Debug.Log($"[PROJECTILE] Damaged summoned wall");
                    }
                    break;
                }
            }

            return true;
        }

        return false;
    }

    private void Impact(GameObject hitTarget)
    {
        if (hasImpacted) return;
        hasImpacted = true;

        onHit?.Invoke(hitTarget);
        Destroy(gameObject);
    }

    private void ImpactAtPosition(Vector3 position)
    {
        if (hasImpacted) return;
        hasImpacted = true;

        Collider2D hit = Physics2D.OverlapPoint(position, LayerMask.GetMask("Player"));
        if (hit != null)
        {
            onHit?.Invoke(hit.gameObject);
        }

        Destroy(gameObject);
    }

    private void ImpactDirect()
    {
        if (hasImpacted) return;
        hasImpacted = true;

        onImpactAtPosition?.Invoke(transform.position);
        Destroy(gameObject);
    }

    private void roate(Vector3 dir)
    {
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + spriteFacingOffset);
    }
}