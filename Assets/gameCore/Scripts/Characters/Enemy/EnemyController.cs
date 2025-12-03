using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Tilemaps;
using static UnityEngine.UI.Image;

public class EnemyController : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;
    [SerializeField] public EnemyDataSO enemyData;
    public ItemInstance dropItem;
    public Tilemap tilemap;
    public float damageTakenThisTurn { get; private set; }
    [SerializeField] float currentHP;

    public EnemyInstance instance { get; private set; }
    [SerializeField] private Healthbar healthbarPrefab;

    [SerializeField] private Animator anim;
    [SerializeField] public Transform projOrigin;
    public SpriteRenderer sr;
  
    private Dictionary<EnemyAbilitySO, int> abilityCooldowns = new Dictionary<EnemyAbilitySO, int>();
    private Healthbar healthbarInstance;
    [SerializeField] private BossHealthbar bossHealthbarPrefab;
    private BossHealthbar bossHealthbarInstance;
    private bool isFullySetup = false;
    [SerializeField] Vector3Int debugcl;
    public bool isAction = false;
    private Coroutine currentActionCoroutine;
    private void Awake()
    {
        damageTakenThisTurn = 0f;
    }

    public void Setup(EnemyDataSO data, Transform player, Tilemap map, ItemInstance genItem)
    {
        enemyData = data;
        instance = new EnemyInstance(enemyData, genItem);
        tilemap = map;
        playerTransform = player;
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        
       
        if (enemyData.behavior is BossBehaviorSO bossBehavior)
        {
            
            if (bossBehavior.HasPhases())
            {
                
                instance.currentBossPhaseIndex = 0;
            }
            else
            {
                instance.currentBossPhaseIndex = -1;
            }
        }

        if (healthbarPrefab != null)
        {
            healthbarInstance = Instantiate(healthbarPrefab, transform.position, Quaternion.identity);
            healthbarInstance.SetTarget(transform);
            healthbarInstance.UpdateHealthbar(instance.currentHealth, enemyData.Mhealth);
        }
        // Check if this enemy is a boss
        if (enemyData != null && enemyData.behavior is BossBehaviorSO)
        {
            if (bossHealthbarPrefab != null)
            {
                bossHealthbarInstance = Instantiate(bossHealthbarPrefab);
                bossHealthbarInstance.Show();
                bossHealthbarInstance.SetHealth(instance.currentHealth, enemyData.Mhealth);
            }
        }
        else
        {
            Debug.Log("[ENEMY] Not a boss, no boss healthbar instantiated.");
        }

        Vector3Int spawnCell = tilemap.WorldToCell(transform.position);
        var footprint = enemyData.footprint.width > 0 ? enemyData.footprint : new footsprint { width = 1, height = 1 };

        foreach (var cell in footprint.getprints(spawnCell))
        {
            TileInstance tile = TileManager.Instance?.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = true;
                tile.isReserved = false;
            }
        }
        isFullySetup = true;
        TurnManager.Instance?.RegisterEnemy(this);
        Debug.Log($"[ENEMY SETUP] {enemyData.enemyName} at {spawnCell} with footprint {footprint.width}x{footprint.height}");

    }

    private void OnEnable()
    {
        if (isFullySetup)
        {
            TurnManager.Instance?.RegisterEnemy(this);
        }
    }

    private void OnDisable()
    {
        TurnManager.Instance?.UnregisterEnemy(this);
        if (tilemap != null && enemyData != null) {
            Vector3Int origin = tilemap.WorldToCell(transform.position);
            var footprint = enemyData.footprint.width > 0 ? enemyData.footprint : new footsprint { width = 1, height = 1 };
            foreach (var cell in footprint.getprints(origin))
            {
                TileInstance tile = TileManager.Instance.GetTileInstance(cell);
                if (tile != null)
                {
                    tile.hasCharacter = false;
                    tile.isReserved = false;
                }
            }
        }
    }

    public void ResetTurnState()
    {
        damageTakenThisTurn = 0f;
    }
    

    
    public virtual void OnPhaseTransition(int oldPhaseIndex, int newPhaseIndex, BossPhase newPhase)
    {
        StartCoroutine(HandlePhaseTransition(oldPhaseIndex, newPhaseIndex, newPhase));
    }
    private IEnumerator HandlePhaseTransition(int oldPhaseIndex, int newPhaseIndex, BossPhase newPhase)
    {
        isAction = true;

        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetInteger("Phase", newPhaseIndex);
            anim.SetTrigger("turans");

            Debug.Log($"[PHASE TRANSITION] {gameObject.name} → {newPhase.phaseName}");
        }
        BossBehaviorSO bossBehavior = instance.data.behavior as BossBehaviorSO;
        float delay = bossBehavior != null ? bossBehavior.phaseTransitionDelay : 0.5f;
        yield return new WaitForSeconds(delay);
        if (newPhase.triggerVisualEffect)
        {
            Debug.Log($"[PHASE TRANSITION] Visual effect for {newPhase.phaseName}");
            
        }

        isAction = false;
    }
    public void TakeTurn()
    {
        if (!isFullySetup || instance == null || enemyData == null)
        {
            Debug.LogWarning($"[ENEMY] {gameObject.name} premature lmao");
            return;
        }

        if (currentActionCoroutine != null)
        {
            StopCoroutine(currentActionCoroutine);
        }
        currentActionCoroutine = StartCoroutine(TakeTurnWithTracking());
    }
    private IEnumerator TakeTurnWithTracking()
    {
        isAction = true;

        ResetTurnState();
        anim.ResetTrigger("move");
        anim.ResetTrigger("attack");

        // Check for death
        if (instance == null)
        {
            isAction = false;
            yield break;
        }

        if (instance.currentHealth <= 0f)
        {
            onDeath();
            Destroy(gameObject);
            isAction = false;
            yield break;
        }

        var summonedWall = GetComponent<SummonedWall>();
        if (summonedWall != null)
        {
            summonedWall.OnEnemyTurn();
            isAction = false;
            yield break;
        }

        Debug.Log($"[ENEMY] {gameObject.name} TakeTurn HP:{instance.currentHealth}");

        if (playerTransform == null || tilemap == null)
        {
            isAction = false;
            yield break;
        }

        if (instance.isStunned)
        {
            Debug.Log($"[ENEMY] {gameObject.name} is stunned");
            isAction = false;
            yield break;
        }

        // Check pending ability
        if (instance.currentPendingAbility != null)
        {
            instance.currentPendingAbility.turnsRemaining--;

            if (instance.currentPendingAbility.turnsRemaining <= 0)
            {
                var ability = instance.currentPendingAbility.ability;
                Debug.Log($"[BOSS ABILITY] {gameObject.name} executes {ability.abilityName}!");

                ability.Execute(gameObject, instance.currentPendingAbility.targetObject, tilemap);

       
                yield return new WaitForSeconds(1.0f);

                TileManager.Instance.ClearatemptHighlight();
                instance.currentPendingAbility = null;
                anim.ResetTrigger("ready");
                anim.ResetTrigger("attack");
                anim.ResetTrigger("use");
            }
            else
            {
                Debug.Log($"[BOSS ABILITY] {gameObject.name} channeling {instance.currentPendingAbility.ability.abilityName} - {instance.currentPendingAbility.turnsRemaining} turn(s) remaining");
            }

            isAction = false;
            yield break;
        }

       
        if (enemyData != null && enemyData.behavior != null)
        {
            enemyData.behavior.Act(gameObject, playerTransform.gameObject, tilemap);
        }

        // Wait for any animations/projectiles to complete
        yield return new WaitForSeconds(0.5f);

        isAction = false;
    }
    public IEnumerator attackSequence(Vector3Int targetcell)
    {
        Vector3Int curr = tilemap.WorldToCell(transform.position);
        Vector3Int diff = targetcell - curr;
        int x = Mathf.Clamp(diff.x, -1, 1);
        int y = Mathf.Clamp(diff.y, -1, 1);
        Vector3 castDir = new Vector3(x, y, 0);
        flipAttack(castDir);
        anim.SetTrigger("attack");
        
        yield return new WaitForSeconds(0.5f);
    }
    public void flipAttack(Vector3 direction)
    {
        if (sr == null) return;

        if (direction.x > 0)
            sr.flipX = true;
        else if (direction.x < 0)
            sr.flipX = false;

    }
    public void TickStatusEffects()
    {
        if (instance == null)
        {
            Debug.LogWarning($"[STATUS] {gameObject.name} has null instance!");
            return;
        }

        bool died = instance.TickEffects(this);

        if (died)
        {
            Debug.Log($"[STATUS] {gameObject.name} died from status effects!");
        }
    }

    public void TakeDamage(float amount)
    {
        if (instance == null) return;

        float previousHealth = instance.currentHealth;

        // Check if boss has phase system with damage capping
        BossBehaviorSO bossBehavior = enemyData.behavior as BossBehaviorSO;
        if (bossBehavior != null && bossBehavior.HasPhases())
        {
            // Cap damage to current phase threshold
            amount = bossBehavior.CapDamageToPhase(this, amount);
        }

        instance.currentHealth -= amount;
        damageTakenThisTurn += amount;

        if (healthbarInstance != null)
            healthbarInstance.UpdateHealthbar(instance.currentHealth, enemyData.Mhealth);

        Debug.Log($"[DAMAGE] {gameObject.name} took {amount} damage! {previousHealth} -> {instance.currentHealth} HP");

        if (bossHealthbarInstance != null)
            bossHealthbarInstance.SetHealth(instance.currentHealth, enemyData.Mhealth);

        // Check for phase transition (for bosses)
        if (bossBehavior != null && bossBehavior.HasPhases())
        {
            bossBehavior.CheckAndTransitionPhase(this, previousHealth, instance.currentHealth);
        }

        if (instance.currentHealth <= 0f)
        {
            Debug.Log($"[DEATH] {gameObject.name} has died!");
            onDeath();
            Destroy(gameObject);
            return;
        }

        currentHP = instance.currentHealth;
    }
    public void Heal(float amount)
    {
        if (instance == null) return;

        float previousHealth = instance.currentHealth;
        instance.currentHealth = Mathf.Min(instance.currentHealth + amount, enemyData.Mhealth);

        if (healthbarInstance != null)
            healthbarInstance.UpdateHealthbar(instance.currentHealth, enemyData.Mhealth);

        if (bossHealthbarInstance != null)
            bossHealthbarInstance.SetHealth(instance.currentHealth, enemyData.Mhealth);

        Debug.Log($"[HEAL] {gameObject.name} healed {amount}! {previousHealth} -> {instance.currentHealth} HP");
    }
    public void onDeath()
    {
        // Remove the healthbar
        if (healthbarInstance != null)
        {
            Destroy(healthbarInstance.gameObject);
        }
        if (bossHealthbarInstance != null)
        {
            bossHealthbarInstance.Hide();
            Destroy(bossHealthbarInstance.gameObject);
        }


        if (QuestManager.Instance != null && enemyData != null)
        {
            QuestManager.Instance.EnemyDefeated(enemyData.enemyName);
        }

        //  Give XP reward to player
        PlayerResources playerResources = playerTransform.GetComponent<PlayerResources>();
        if (playerResources != null && enemyData != null)
        {
            int xpReward = enemyData.Xpdrop;
            playerResources.AddXP(xpReward);
            Debug.Log($"[XP] Player gained {xpReward} XP from killing {enemyData.enemyName}");
        }
        
        Vector3Int center = tilemap.WorldToCell(transform.position);
        footsprint footprint = enemyData.footprint.width > 0 ? enemyData.footprint : new footsprint { width = 1, height = 1 };    
        foreach(var cell in footprint.getprints(center))
        {
            TileInstance tile = TileManager.Instance.GetTileInstance(cell);
            if (tile != null)
            {
                tile.hasCharacter = false;
                tile.isReserved = false;
            }
        }

        Vector3Int spawnCell = center;
        TileInstance originTile = TileManager.Instance.GetTileInstance(center);

        if (originTile != null && (originTile.hasItem || originTile.tileData == null || !originTile.tileData.isWalkable))
        {
            foreach (var neighbor in GetNeighbors(spawnCell, tilemap))
            {
                TileInstance neighborTile = TileManager.Instance.GetTileInstance(neighbor);
                if (neighborTile != null && !neighborTile.hasItem && neighborTile.tileData != null && neighborTile.tileData.isWalkable)
                {
                    spawnCell = neighbor;
                    break;
                }
            }
        }
        if (instance.dropItem != null && instance.dropItem.item.basePrefab != null)
        {
            GameObject spawnedItem = Instantiate(instance.dropItem.item.basePrefab, tilemap.GetCellCenterWorld(spawnCell), Quaternion.identity);
            igRune itemComponent = spawnedItem.GetComponent<igRune>();
            if (itemComponent != null)
                    itemComponent.spawnItem(instance.dropItem, spawnCell, tilemap);
        }
    }


    private List<Vector3Int> FindPath(Vector3Int goal, Tilemap t, float hMod = 1f)
    {
        Vector3Int start = t.WorldToCell(transform.position);
        if (start == goal) return new List<Vector3Int> { start };
        var footprint = enemyData.footprint.width > 0 ? enemyData.footprint : new footsprint { width = 1, height = 1 };
        var openSet = new HashSet<Vector3Int> { start };
        var cameFrom = new Dictionary<Vector3Int, Vector3Int>();
        var gScore = new Dictionary<Vector3Int, float> { [start] = 0f };
        var fScore = new Dictionary<Vector3Int, float> { [start] = Heuristic(start, goal) };
        var closedSet = new HashSet<Vector3Int>(); 

        int maxIterations = 100; 
        int iterations = 0;

        while (openSet.Count > 0 && iterations < maxIterations)
        {
            iterations++;
            
            // pick node in openSet with lowest fScore
            Vector3Int current = default;
            float bestF = float.MaxValue;
            foreach (var n in openSet)
            {
                float f = fScore.ContainsKey(n) ? fScore[n] : float.MaxValue;
                if (f < bestF) { bestF = f; current = n; }
            }

            if (current == goal)
                return ReconstructPath(cameFrom, current);

            openSet.Remove(current);
            closedSet.Add(current);

            foreach (var neighbor in GetNeighborsForFootprint(current, t, footprint))
            {
                if (closedSet.Contains(neighbor))
                    continue;

                float tentativeG = gScore[current] + 1f;
                if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    float h = Heuristic(neighbor, goal);
                    fScore[neighbor] = tentativeG + h * hMod;
                    openSet.Add(neighbor);
                }
            }
        }

        
        if (closedSet.Count > 0)
        {
            Debug.Log($"[PATHFINDING] No direct path found for {footprint.width}x{footprint.height} enemy from {start} to {goal}, returning closest reachable position.");
           
            Vector3Int closest = start;
            float closestDistance = Heuristic(start, goal);
            foreach (var visited in closedSet)
            {
                float dist = Heuristic(visited, goal);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closest = visited;
                }
            }
            
            if (closest != start)
            {
                return ReconstructPath(cameFrom, closest);
            }
        }
        Debug.Log($"[PATHFINDING] No path found for {footprint.width}x{footprint.height} enemy from {start} to {goal}");
        return null;
    }
    private List<Vector3Int> GetNeighborsForFootprint(Vector3Int cell, Tilemap t, footsprint footprint)
    {
        var offsets = new Vector3Int[]
        {
        Vector3Int.right, Vector3Int.left,
        Vector3Int.up, Vector3Int.down,
        new Vector3Int(1,1,0), new Vector3Int(-1,1,0),
        new Vector3Int(1,-1,0), new Vector3Int(-1,-1,0)
        };

        var neighbors = new List<Vector3Int>();
        foreach (var offset in offsets)
        {
            Vector3Int neighbor = cell + offset;

            
            if (isAreaWalkable(neighbor, footprint))
            {
                neighbors.Add(neighbor);
            }
        }

        return neighbors;
    }
    private int Heuristic(Vector3Int a, Vector3Int b)
    {
        return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    }

    private List<Vector3Int> ReconstructPath(Dictionary<Vector3Int, Vector3Int> cameFrom, Vector3Int current)
    {
        var path = new List<Vector3Int> { current };
        var visited = new HashSet<Vector3Int> { current }; // Track visited nodes to prevent cycles
        int maxPathLength = 1000; // Safety limit for path length
        int iterations = 0;
        
        while (cameFrom.ContainsKey(current) && iterations < maxPathLength)
        {
            iterations++;
            current = cameFrom[current];
            
            // Cycle detection: if we've seen this node before, break to prevent infinite loop
            if (visited.Contains(current))
            {
                Debug.LogWarning($"ReconstructPath: Cycle detected at {current}, breaking to prevent infinite loop");
                break;
            }
            
            visited.Add(current);
            path.Insert(0, current);
        }
        
        if (iterations >= maxPathLength)
        {
            Debug.LogWarning($"ReconstructPath: Exceeded max path length, path may be incomplete");
        }
        
        return path;
    }

    private List<Vector3Int> GetNeighbors(Vector3Int cell, Tilemap t)
    {
        var offsets = new Vector3Int[]
        {
            Vector3Int.right, Vector3Int.left,
            Vector3Int.up, Vector3Int.down,
            new Vector3Int(1,1,0), new Vector3Int(-1,1,0),
            new Vector3Int(1,-1,0), new Vector3Int(-1,-1,0)
        };
        var neighbors = new List<Vector3Int>();
        foreach (var offset in offsets)
        {
            Vector3Int neighbor = cell + offset;
            if (!t.HasTile(neighbor)) continue;
            TileInstance ti = TileManager.Instance.GetTileInstance(neighbor);
            if (ti != null && ti.tileData != null && ti.tileData.isWalkable)
                neighbors.Add(neighbor);
        }
        return neighbors;
    }

public bool MoveTo(Vector3Int goalCell)
{
    if (tilemap == null) return false;

    Vector3Int start = tilemap.WorldToCell(transform.position);
    if (start == goalCell) return false;
    var footprint = enemyData.footprint.width > 0 ? enemyData.footprint : new footsprint { width = 1, height = 1 };
    Debug.Log($"[MOVE START] {gameObject.name} ({footprint.width}x{footprint.height}) trying to move from {start} to {goalCell}");
    
    var path = FindPath(goalCell, tilemap, 1f);
    if (path == null || path.Count < 2)
    {
            // fallback movement if path not found
            Debug.Log($"[MOVE] No path found, trying fallback");
            Vector3Int fallbackStep = GetFallbackStep(goalCell);
            if (fallbackStep == Vector3Int.zero)
            {
                Debug.Log($"[MOVE FAILED] No fallback available");
                return false;
            }
        if (!isAreaWalkable(fallbackStep, footprint))
        {
            Debug.Log($"[MOVE] Fallback {fallbackStep} not walkable");
            return false;
        }
            if (!EnemyManager.instance.cellReservation(fallbackStep, footprint, start))
            {
                Debug.Log($"[MOVE FAILED] Could not reserve fallback {fallbackStep}");
                return false;
            }


            ExecuteMoveToCell(fallbackStep, start, footprint);
        return true;
    }

    Vector3Int nextStep = path[1];
        if (!isAreaWalkable(nextStep, footprint))
        {
            Debug.Log($"[MOVE] Path step {nextStep} not walkable");
            return false;
        }

        if (!EnemyManager.instance.cellReservation(nextStep, footprint, start))
        {
            Debug.Log($"[MOVE FAILED] Reservation failed for {nextStep}");
            return false;
        }
        Debug.Log($"[MOVE] {gameObject.name} moving from {start} to {nextStep}");
        ExecuteMoveToCell(nextStep, start, footprint);
        return true;
}

private void ExecuteMoveToCell(Vector3Int nextStep, Vector3Int start, footsprint footprint)
{
    Vector3 targetCell = tilemap.GetCellCenterWorld(nextStep);
    StartCoroutine(moveAnimationWithReservation(transform.position, targetCell, 0.5f, footprint, start, nextStep));
}

private IEnumerator moveAnimationWithReservation(Vector3 startPos, Vector3 endPos, float duration, footsprint footprint, Vector3Int oldPos, Vector3Int newPos)
{
    Vector3 movedir = endPos - startPos;
    flipAttack(movedir);
    anim.SetTrigger("move");
        
        
    float elapsed = 0f;
    while (elapsed < duration)
    {
        transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
        elapsed += Time.deltaTime;
        yield return null;
    }

    transform.position = endPos;

    // clear old footprint
    foreach (var cell in footprint.getprints(oldPos))
    {
        var tile = TileManager.Instance.GetTileInstance(cell);
        if (tile != null)
        {
            tile.hasCharacter = false;
            tile.isReserved = false;
        }
    }

    // set new footprint as occupied
    foreach (var cell in footprint.getprints(newPos))
    {
        var tile = TileManager.Instance.GetTileInstance(cell);
        if (tile != null)
        {
            tile.hasCharacter = true;
            tile.isReserved = false;
        }
    }
}

private Vector3Int GetFallbackStep(Vector3Int goalCell)
{
        Vector3Int start = tilemap.WorldToCell(transform.position);
        Vector3Int dir = goalCell - start;
        int x = Mathf.Clamp(dir.x, -1, 1);
        int y = Mathf.Clamp(dir.y, -1, 1);
        Vector3Int directStep = start + new Vector3Int(x, y, 0);
        var footprint = enemyData.footprint.width > 0 ? enemyData.footprint : new footsprint { width = 1, height = 1 };

        Debug.Log($"[FALLBACK] Goal: {goalCell}, Start: {start}, Direction: ({x},{y})");

        // Try direct diagonal first
        if (isAreaWalkable(directStep, footprint))
        {
            Debug.Log($"[FALLBACK] Direct diagonal step {directStep} is valid");
            return directStep;
        }

        var priorityOffsets = new List<Vector3Int>();


        if (x != 0)
            priorityOffsets.Add(new Vector3Int(x, 0, 0));

        if (y != 0)
            priorityOffsets.Add(new Vector3Int(0, y, 0));


        foreach (var offset in priorityOffsets)
        {
            Vector3Int step = start + offset;
            if (isAreaWalkable(step, footprint))
            {
                Debug.Log($"[FALLBACK] Priority cardinal step {step} is valid (offset: {offset})");
                return step;
            }
        }

   
        Vector3Int[] cardinalOffsets = {
        Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down
    };

        foreach (var offset in cardinalOffsets)
        {
      
            if (priorityOffsets.Contains(offset))
                continue;

            Vector3Int step = start + offset;
            if (isAreaWalkable(step, footprint))
            {
                Debug.Log($"[FALLBACK] Alternative cardinal step {step} is valid");
                return step;
            }
        }


        Vector3Int[] diagonalOffsets = {
        new Vector3Int(1,1,0), new Vector3Int(-1,1,0),
        new Vector3Int(1,-1,0), new Vector3Int(-1,-1,0)
    };

        foreach (var offset in diagonalOffsets)
        {
          
            if (offset.x == x && offset.y == y)
                continue;

            Vector3Int step = start + offset;
            if (isAreaWalkable(step, footprint))
            {
                Debug.Log($"[FALLBACK] Diagonal fallback step {step} is valid");
                return step;
            }
        }

        Debug.Log("[FALLBACK] No valid steps found");
        return Vector3Int.zero;
    }

    public bool isAreaWalkable(Vector3Int center, footsprint footprint)
    {
        Vector3Int currentPos = tilemap.WorldToCell(transform.position);
        var currentFootprint = footprint.getprints(currentPos);

        foreach (var cell in footprint.getprints(center))
        {
            TileInstance tile = TileManager.Instance.GetTileInstance(cell);
            if (tile == null || tile.tileData == null || !tile.tileData.isWalkable)
                return false;

            // Skip if it's part of our current position
            if (currentFootprint.Contains(cell))
                continue;

            // Block if tile has character OR spawned object (walls)
            if (tile.hasCharacter || tile.isReserved)
            {
                Debug.Log($"[ENEMY MOVEMENT] Cell {cell} blocked - hasCharacter: {tile.hasCharacter}, isReserved: {tile.isReserved}");
                return false;
            }
        }
        return true;
    }

    public bool OccupiesCell(Vector3Int cell)
{
    Vector3Int origin = tilemap.WorldToCell(transform.position);
    foreach (var c in enemyData.footprint.getprints(origin))
    {
        if (c == cell) return true;
    }
    return false;
}




    // Legacy 
    public bool moveTo(Vector3Int goalCell, float heuristicMod)
    {
        var path = FindPath(goalCell, tilemap, heuristicMod);
        if (path != null && path.Count > 1)
        {
            Vector3Int nextMove = path[1];
            return MoveTo(nextMove);
        }
        return false;
    }

    public bool TryUseAbility(EnemyAbilitySO ability, GameObject target)
    {
        if (ability == null) return false;

        if (abilityCooldowns.ContainsKey(ability) && abilityCooldowns[ability] > 0)
            return false;

        var context = SituationalAwareness.AnalyzeSituation(gameObject, target, tilemap, enemyData?.behavior);
        if (!ability.CanUse(gameObject, target, tilemap, context))
            return false;
        if (ability.attempt)
        {

            List<Vector3Int> targetCells = ability.GetTargetCells(gameObject, target, tilemap);

            if (targetCells == null || targetCells.Count == 0)
            {
                Debug.LogWarning($"[BOSS ABILITY] {ability.abilityName} requires warning but has no target cells!");
                return false;
            }

            instance.currentPendingAbility = new PendingAbility(ability, targetCells, ability.turns, target);

            TileManager.Instance.HighlightBossAbility(targetCells);
            abilityCooldowns[ability] = ability.cooldownTurns;
            Vector3 directionToTarget = target.transform.position - transform.position;
            if (sr != null)
            {
                if (directionToTarget.x > 0)
                    sr.flipX = true;
                else if (directionToTarget.x < 0)
                    sr.flipX = false;
            }

          
            if (anim != null)
            {
                anim.SetTrigger("ready");
            }
            Debug.Log($"[BOSS ABILITY] {gameObject.name} begins warning for {ability.abilityName} - {ability.turns} turn(s)");


            return true;
        }

        bool success = ability.Execute(gameObject, target, tilemap);
        if (success)
        {
            abilityCooldowns[ability] = ability.cooldownTurns;
            Debug.Log($"{gameObject.name} used {ability.abilityName}");
        }
        return success;
    }
    public bool IsAbilityOnCooldown(EnemyAbilitySO ability)
    {
        if (ability == null) return false;
        return abilityCooldowns.ContainsKey(ability) && abilityCooldowns[ability] > 0;
    }

    public int GetAbilityCooldownRemaining(EnemyAbilitySO ability)
    {   
        if (ability == null) return 0;
        if (abilityCooldowns.ContainsKey(ability))
            return abilityCooldowns[ability];
        return 0;
    }
    public void TickAbilityCooldowns()
    {
        var snapshot = new List<KeyValuePair<EnemyAbilitySO, int>>(abilityCooldowns);
        var abilitiesToRemove = new List<EnemyAbilitySO>();

        foreach (var kvp in snapshot)
        {
            var ability = kvp.Key;
            int remaining = kvp.Value;

            if (remaining <= 0)
                continue;

            int newRemaining = remaining - 1;
            if (abilityCooldowns.ContainsKey(ability))
                abilityCooldowns[ability] = newRemaining;

            if (newRemaining == 0)
            {
                try
                {
                    ability.OnCooldownComplete(gameObject);
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                }

                if (abilityCooldowns.ContainsKey(ability))
                    abilitiesToRemove.Add(ability);
            }
        }

        foreach (var ability in abilitiesToRemove)
            abilityCooldowns.Remove(ability);
    }
    
    private void OnDrawGizmosSelected()
    {
        if (tilemap == null || enemyData.footprint.width <=0 || enemyData.footprint.height <=0) return;
        Vector3Int cell = tilemap.WorldToCell(transform.position);
        Gizmos.color = Color.yellow;
        foreach(var ell in enemyData.footprint.getprints(cell))
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(tilemap.GetCellCenterWorld(ell), tilemap.cellSize);
        }   
    }
}