using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement Instance { get; private set; }
    private Tilemap tilemap => TileManager.Instance.MainTilemap;
    [SerializeField] float ms = 3.6f;
    private LayerMask enemyLayer => LayerMask.GetMask("Enemy");
    [SerializeField] public GameObject actionMenu;
    private Camera mainCamera => Camera.main;
    private Tilemap uninteractablesTilemap => TileManager.Instance.Uninteractables;
    [SerializeField] public PlayerSpellController playerSpellController;
    [SerializeField] private AudioSource audioSource;
    private PlayeranimController animcontroller;
    private Vector3Int lastCellPos;
    public Vector3Int bdSpawnRef;
    public Vector3Int LASTcellpos => lastCellPos;
    private bool actionMenuCheck = false;
    private bool didMoveThisTouch = false;
    public bool inputBlocked = false;
    public bool tileBlocked = false;
    private bool touchStartedOverUI = false;
    public bool isMoving = false;
    [SerializeField] private GameObject targetMarker;
    private Vector3Int? currentTargetTile = null;
    private bool interruptedByDamage = false;
    private bool suppressInputDuringAutoMove = false;

    public void ForceSetLastCell(Vector3Int cellPos)
    {
        lastCellPos = cellPos;
    }

    private void Start()
    {
        Vector3Int startCell = tilemap.WorldToCell(transform.position);
        transform.position = tilemap.GetCellCenterWorld(startCell);

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        animcontroller = GetComponent<PlayeranimController>();
    }

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        inputBlocked = false;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        inputBlocked = false;
    }

    private bool IsBlockedByUninteractables(Vector3Int cellPos)
    {
        return uninteractablesTilemap != null && uninteractablesTilemap.HasTile(cellPos);
    }

    private void Update()
    {
        // block input if not player's turn, blocked by other systems, or we explicitly suppress during an auto-move
        if (TurnManager.Instance.CurrentTurn != TurnManager.Turn.Player || inputBlocked || suppressInputDuringAutoMove)
            return;
        if (tileBlocked)
            return;

        if (Touchscreen.current == null || Touchscreen.current.touches.Count == 0)
        {
            HandleKeyboard();
            return;
        }

        var touch = Touchscreen.current.touches[0];
        var sP = touch.position.ReadValue();
        float camZ = Mathf.Abs(mainCamera.transform.position.z);
        var wP = mainCamera.ScreenToWorldPoint(new Vector3(sP.x, sP.y, camZ));
        var cellPos = tilemap.WorldToCell(wP);

        switch (touch.phase.ReadValue())
        {
            case TouchPhase.Began:
                touchStartedOverUI = false;
                if (EventSystem.current != null)
                {
                    if (Input.mousePresent && EventSystem.current.IsPointerOverGameObject())
                        touchStartedOverUI = true;

                    if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
                    {
                        if (EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue()))
                            touchStartedOverUI = true;
                    }
                }

                lastCellPos = cellPos;
                actionMenuCheck = actionMenu.activeSelf;
                break;

            case TouchPhase.Stationary:
            case TouchPhase.Moved:
                lastCellPos = cellPos;
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                if (touchStartedOverUI)
                    return;

                bool pointerOverUI = false;
                if (EventSystem.current != null)
                {
                    if (Input.mousePresent && EventSystem.current.IsPointerOverGameObject())
                        pointerOverUI = true;

                    if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
                    {
                        if (EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue()))
                            pointerOverUI = true;
                    }
                }
                if (pointerOverUI)
                    return;

                if (actionMenuCheck)
                {
                    actionMenu.SetActive(false);
                    return;
                }
                else if (tilemap.HasTile(lastCellPos) && !didMoveThisTouch)
                {
                    if (SpellTargeting.Instance != null && SpellTargeting.Instance.IsQuickCasting)
                    {
                        SpellTargeting.Instance.OnTileTapped(lastCellPos);
                    }
                    else
                    {
                        OpenActionMenu(lastCellPos);
                    }
                }

                didMoveThisTouch = false;
                return;
        }
    }

    private void HandleKeyboard()
    {
        Vector3Int cur = tilemap.WorldToCell(transform.position);
        Vector3Int tgt = cur;

        if (Keyboard.current.wKey.wasPressedThisFrame ||
            Keyboard.current.upArrowKey.wasPressedThisFrame)
        {
            tgt += Vector3Int.up;
        }
        else if (Keyboard.current.sKey.wasPressedThisFrame ||
                 Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            tgt += Vector3Int.down;
        }
        else if (Keyboard.current.aKey.wasPressedThisFrame ||
                 Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            tgt += Vector3Int.left;
        }
        else if (Keyboard.current.dKey.wasPressedThisFrame ||
                 Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            tgt += Vector3Int.right;
        }

        if (tgt != cur && tilemap.HasTile(tgt) && !IsEnemyAtCell(tgt) && !IsBlockedByUninteractables(tgt))
        {
            TileDataSO tgtData = TileManager.Instance.callRep(tgt);
            if (tgtData == null || !tgtData.isWalkable)
                return;

            transform.position = tilemap.GetCellCenterWorld(tgt);
            PlayTileStepSound(tgt);
            TurnManager.Instance.EndPlayerTurn();
        }
    }

    public void MovePlayer(Vector3Int cellPos)
    {
        if (inputBlocked) return;

        // begin suppression for the whole auto-move sequence
        suppressInputDuringAutoMove = true;
        // hide any open action menu (just in case)
        if (actionMenu != null && actionMenu.activeSelf) actionMenu.SetActive(false);

        inputBlocked = true;
        isMoving = true;
        interruptedByDamage = false;

        Vector3Int cur = tilemap.WorldToCell(transform.position);

        if (cur == cellPos)
        {
            isMoving = false;
            inputBlocked = false;
            suppressInputDuringAutoMove = false;
            return;
        }

        // initial straight line
        List<Vector3Int> path = GetBresenhamLine(cur, cellPos);
        if (path.Count > 0 && path[0] == cur) path.RemoveAt(0);

        List<Vector3Int> validPath = new List<Vector3Int>();
        HashSet<Vector3Int> visitedDetours = new HashSet<Vector3Int>(); // prevents loops

        int idx = 0;
        while (idx < path.Count)
        {
            Vector3Int step = path[idx];

            // basic checks
            TileDataSO stepData = TileManager.Instance.callRep(step);
            bool hasTile = tilemap.HasTile(step);
            bool occupied = IsEnemyAtCell(step);
            bool blockedByUninteract = IsBlockedByUninteractables(step);
            bool walkable = (stepData != null && stepData.isWalkable);

            if (!hasTile || occupied || blockedByUninteract || !walkable)
            {
                // try to bypass using a local detour
                Vector3Int prev = validPath.Count > 0 ? validPath[validPath.Count - 1] : cur;
                List<Vector3Int> bypass = FindBypassPath(prev, step, cellPos, visitedDetours, tilemap);
                if (bypass != null && bypass.Count > 0)
                {
                    // append the bypass first step(s) into validPath, then rebuild remainder path from bypass end
                    // we expect bypass[0] to be adjacent to prev
                    validPath.AddRange(bypass);

                    // recompute straight path from last bypass tile to target
                    Vector3Int newStart = validPath[validPath.Count - 1];
                    path = GetBresenhamLine(newStart, cellPos);
                    if (path.Count > 0 && path[0] == newStart) path.RemoveAt(0);
                    idx = 0; // start iterating new path
                    continue;
                }
                else
                {
                    // cannot bypass, stop building path
                    break;
                }
            }
            else
            {
                // step is valid; take it
                validPath.Add(step);
                idx++;
            }
        }

        if (validPath.Count == 0)
        {
            isMoving = false;
            inputBlocked = false;
            suppressInputDuringAutoMove = false;
            Debug.Log("Invalid move sa " + cellPos);
            HideTargetMarker();
            return;
        }

        // show marker at actual final reachable tile
        ShowTargetMarker(validPath[validPath.Count - 1]);

        StartCoroutine(MoveAlongPathWithPreStepEnemyTurns(validPath));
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

    // try to find a small bypass when 'step' is blocked.
    private List<Vector3Int> FindBypassPath(Vector3Int prev, Vector3Int blockedStep, Vector3Int target, HashSet<Vector3Int> visitedDetours, Tilemap t)
    {
        // limit to small attempts
        const int MAX_DETOUR_TRIES = 8;

        // prefer neighbors of 'prev' (tiles we can step into from prev)
        var candidates = GetNeighbors(prev, t);

        // sort candidates by closeness to target (Manhattan)
        candidates.Sort((a, b) =>
        {
            int da = Mathf.Abs(a.x - target.x) + Mathf.Abs(a.y - target.y);
            int db = Mathf.Abs(b.x - target.x) + Mathf.Abs(b.y - target.y);
            return da.CompareTo(db);
        });

        int tries = 0;
        foreach (var cand in candidates)
        {
            if (tries++ > MAX_DETOUR_TRIES) break;
            if (visitedDetours.Contains(cand)) continue; // already tried this detour
            if (cand == prev) continue;

            // ensure candidate is not occupied right now
            if (IsEnemyAtCell(cand) || IsBlockedByUninteractables(cand)) continue;
            TileDataSO candData = TileManager.Instance.callRep(cand);
            if (candData == null || !candData.isWalkable) continue;

            // candidate must be adjacent to prev (GetNeighbors(prev) ensures this)
            // compute a new straight line from candidate to target and ensure it is viable initially
            List<Vector3Int> newLine = GetBresenhamLine(cand, target);
            if (newLine.Count > 0 && newLine[0] == cand) newLine.RemoveAt(0);

            // validate the first few steps of newLine so we don't pick a candidate leading immediately into an obstacle
            bool ok = true;
            int checkSteps = Mathf.Min(6, newLine.Count); // check up to N steps ahead
            for (int i = 0; i < checkSteps; i++)
            {
                Vector3Int s = newLine[i];
                if (!t.HasTile(s) || IsEnemyAtCell(s) || IsBlockedByUninteractables(s))
                {
                    ok = false;
                    break;
                }
                TileDataSO sData = TileManager.Instance.callRep(s);
                if (sData == null || !sData.isWalkable)
                {
                    ok = false;
                    break;
                }
            }
            if (!ok)
            {
                visitedDetours.Add(cand);
                continue;
            }

            // return bypass path that includes the candidate tile (one-step detour),
            var bypass = new List<Vector3Int> { cand };
            // append a few starting tiles from newLine to "commit" to the bypass
            int commitCount = Mathf.Min(3, newLine.Count);
            for (int i = 0; i < commitCount; i++) bypass.Add(newLine[i]);

            // mark candidate as visited to avoid infinite looping in future attempts
            visitedDetours.Add(cand);

            return bypass;
        }

        // no bypass found
        return null;
    }

    // move one tile, then give enemies a turn, wait for them, repeat.
    private IEnumerator MoveAlongPathWithPreStepEnemyTurns(List<Vector3Int> path)
    {
        Vector3Int cur = tilemap.WorldToCell(transform.position);

        foreach (var step in path)
        {
            // Recheck if tile is still valid before each step
            TileInstance tile = TileManager.Instance.GetTileInstance(step);
            if (tile == null || tile.hasCharacter || tile.isReserved || !tile.tileData.isWalkable)
            {
                Debug.Log("Path blocked by enemy/obstacle at " + step);
                break;
            }


            // Handle portal tiles
            TileBase portalTile = TileManager.Instance.PortalTilemap.GetTile(step);
            TileDataSO portalTileData = null;
            if (portalTile != null && TileManager.Instance.DataFromTiles.TryGetValue(portalTile, out portalTileData))
            {
              if (portalTileData.isBossPortal && !string.IsNullOrEmpty(portalTileData.destinationScene))
                {
                    // Boss portal - store boss data and spawn point
                    transform.position = tilemap.GetCellCenterWorld(step);
                    PlayTileStepSound(step);
                    PersistentObjectsManager.LastPortalData.SetSpawn(portalTileData.destinationSpawnPoint);
                    if (portalTileData.bossToSpawn != null)
                    {
                        PersistentObjectsManager.LastPortalData.SetBossData(portalTileData.bossToSpawn);
                        Debug.Log($"[Boss Portal] Preparing to spawn {portalTileData.bossToSpawn.enemyName} in {portalTileData.destinationScene}");
                    }
                    else
                    {
                        Debug.LogWarning("[Boss Portal] Boss portal detected but no bossToSpawn assigned!");
                    }
                    isMoving = false;
                    inputBlocked = false;
                    suppressInputDuringAutoMove = false;
                    HideTargetMarker();
                    SimpleSceneLoader.Instance.LoadScene(portalTileData.destinationScene);
                    yield break;
                }
                else if (portalTileData.isPortal)
                {
                    transform.position = tilemap.GetCellCenterWorld(step);
                    PlayTileStepSound(step);

                    string targetScene = portalTileData.destinationScene;
                    Vector3Int targetSpawn = portalTileData.destinationSpawnPoint;

                    var player = GameObject.FindGameObjectWithTag("Player");
                    if (player != null && !string.IsNullOrEmpty(portalTileData.requiredFlagKey))
                    {
                        var flags = player.GetComponent<PlayerFlags>();
                        if (flags != null)
                        {
                            bool hasFlag = flags.GetFlag(portalTileData.requiredFlagKey);
                            if (hasFlag == portalTileData.requiredFlagValue &&
                                !string.IsNullOrEmpty(portalTileData.altDestinationScene))
                            {
                                // override 
                                targetScene = portalTileData.altDestinationScene;
                                targetSpawn = portalTileData.altDestinationSpawnPoint;
                                Debug.Log($"[Portal] Using alternate destination '{targetScene}' due to flag {portalTileData.requiredFlagKey}.");
                            }
                        }
                    }

                    // cleanup suppression before scene load
                    isMoving = false;
                    inputBlocked = false;
                    suppressInputDuringAutoMove = false;
                    HideTargetMarker();

                    PersistentObjectsManager.LastPortalData.SetSpawn(targetSpawn);
                    SimpleSceneLoader.Instance.LoadScene(targetScene);
                    yield break;
                }

                else if (portalTileData.drPortal && !string.IsNullOrEmpty(portalTileData.destinationScene))
                {
                    int mapWidth = 75;
                    int mapHeight = 75;
                    (Vector3Int randomSpawnPoint, int side) = TileDataSO.poortalpointSpawn(mapWidth, mapHeight);
                    transform.position = tilemap.GetCellCenterWorld(step);
                    Debug.Log("poortal spawnpoint is at" + randomSpawnPoint);
                    // cleanup suppression before scene load
                    isMoving = false;
                    inputBlocked = false;
                    suppressInputDuringAutoMove = false;
                    HideTargetMarker();
                    SimpleSceneLoader.Instance.LoadScene(portalTileData.destinationScene);
                    yield break;
                }
            }

            // Move one tile
            Vector3 targetpos = tilemap.GetCellCenterWorld(step);
            animcontroller.moveDirection(step, cur);
            PlayTileStepSound(step);
            yield return StartCoroutine(MovetoCell(targetpos));

            if (interruptedByDamage)
            {
                Debug.Log("Movement interrupted by damage at " + step);
                break;
            }

            // End turn for this step
            TurnManager.Instance.EndPlayerTurn();

            // Wait until enemies finish and turn returns to Player
            yield return new WaitUntil(() => TurnManager.Instance.CurrentTurn == TurnManager.Turn.Player);

            if (interruptedByDamage)
            {
                Debug.Log("Movement stopped after enemy phase due to damage at " + step);
                break;
            }

            cur = step;
        }

        // Cleanup after movement finishes or is interrupted
        isMoving = false;
        interruptedByDamage = false;
        inputBlocked = false;
        suppressInputDuringAutoMove = false;
        HideTargetMarker();
    }

    private void ShowTargetMarker(Vector3Int tilePos)
    {
        if (targetMarker == null) return;

        // Convert tile position to world position (center of tile)
        Vector3 worldPos = TileManager.Instance.MainTilemap.GetCellCenterWorld(tilePos);
        targetMarker.transform.position = worldPos;

        targetMarker.SetActive(true);
        currentTargetTile = tilePos;
    }

    private void HideTargetMarker()
    {
        if (targetMarker == null) return;

        targetMarker.SetActive(false);
        currentTargetTile = null;
    }

    // Smooth movement coroutine (no EndPlayerTurn here)
    private IEnumerator MovetoCell(Vector3 targetcell)
    {
        animcontroller.isMoving();
        while (Vector3.Distance(transform.position, targetcell) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetcell, ms * Time.deltaTime);
            yield return null;
        }

        transform.position = targetcell;
        animcontroller.isIdle();
        yield break;
    }

    private void PlayTileStepSound(Vector3Int cellPos)
    {
        TileDataSO tileData = TileManager.Instance.callRep(cellPos);
        if (tileData != null && audioSource != null)
        {
            AudioClip clipToPlay = tileData.GetRandomStepSound();
            if (clipToPlay != null)
            {
                float pitchVariation = Random.Range(-0.05f, 0.05f);
                audioSource.pitch = 1f + pitchVariation;
                audioSource.PlayOneShot(clipToPlay);
                audioSource.pitch = 1f;
            }
        }
    }

    private void OpenActionMenu(Vector3Int cellPos)
    {
        lastCellPos = cellPos;
        Vector3 worldCenter = tilemap.GetCellCenterWorld(cellPos);
        Vector3 screenPoint = mainCamera.WorldToScreenPoint(worldCenter);

        actionMenu.transform.position = screenPoint;
        actionMenu.SetActive(true);

        var panelScript = actionMenu.GetComponent<ActionPanelScript>();
        if (panelScript != null)
        {
            List<(string, UnityAction)> actions = new List<(string, UnityAction)>();

            TileDataSO tileData = TileManager.Instance.callRep(cellPos);
            if (tileData != null)
            {
                if (tileData.isWalkable && !IsBlockedByUninteractables(cellPos))
                {
                    actions.Add(("Move", () => MovePlayer(cellPos)));
                    actions.Add(("Cast", () => UIManager.Instance.spellbar.openSpellbar(cellPos)));
                }
                if (tileData.isNPC)
                {
                    actions.Add(("Talk", () => NPCManager.Instance.TalkToNPC(cellPos)));
                }
            }
            panelScript.GenerateActionPanel(actions);
        }
    }

    private bool IsEnemyAtCell(Vector3Int cellPos)
    {
        Vector3 worldCenter = tilemap.GetCellCenterWorld(cellPos);
        return Physics2D.OverlapPoint(worldCenter, enemyLayer) != null;
    }


    // Bresenham's line algorithm (2D integer) returning inclusive list from start->end
    private List<Vector3Int> GetBresenhamLine(Vector3Int start, Vector3Int end)
    {
        List<Vector3Int> line = new List<Vector3Int>();

        int x0 = start.x;
        int y0 = start.y;
        int x1 = end.x;
        int y1 = end.y;

        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            line.Add(new Vector3Int(x0, y0, start.z));
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }

        return line;
    }

    public void InterruptMovementOnDamage()
    {
        if (isMoving)
        {
            interruptedByDamage = true;
        }
    }
}

