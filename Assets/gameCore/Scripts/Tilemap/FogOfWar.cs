using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;

public class FogOfWar : MonoBehaviour
{
    [Header("References")]
    public Tilemap fogTilemap;           // leave null in inspector if using persistAcrossScenes
    public TileBase fogTile_Heavy;
    public TileBase fogTile_Medium;
    public TileBase fogTile_Light;
    public Transform player;             // leave null to find by tag "Player"

    [Header("Settings")]
    public int visionRadius = 5;

    [Header("Scene / Persistence")]
    public bool persistAcrossScenes = true;   // set true if you want one controller to survive
    public bool persistRevealedTiles = false;
    public string[] scenesWithoutFog;

    private BoundsInt fogBounds;
    private Vector3Int lastPlayerCell;
    private static HashSet<Vector3Int> persistedVisible = new HashSet<Vector3Int>();

    void Awake()
    {
        if (persistAcrossScenes)
        {
            // ensure single instance
            FogOfWar[] all = FindObjectsOfType<FogOfWar>();
            if (all.Length > 1)
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        // Try assign immediately (useful when the FogController is scene-local)
        TryAutoAssignReferences();
        // If using persistent controller, Start may be called only once -- scene changes handled in OnSceneLoaded
        if (fogTilemap != null)
        {
            SetupFogForCurrentScene();
        }
    }

    // Called when a new scene is finished loading
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Start coroutine so we wait one frame and allow scene objects' Awake/Start to run
        StartCoroutine(AssignReferencesNextFrame(scene));
    }

    IEnumerator AssignReferencesNextFrame(Scene scene)
    {
        yield return null; // wait a frame

        // If inspector-assigned (and valid) keep it; otherwise try to find
        if (fogTilemap == null)
        {
            // Search root GameObjects of the loaded scene for a Tilemap named "FogTilemap"
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Tilemap tm = root.GetComponentInChildren<Tilemap>(true);
                if (tm != null)
                {
                    // Match by name of the GameObject (you can change this logic as needed)
                    if (tm.gameObject.name == "FogTilemap" || root.name == "FogTilemap")
                    {
                        fogTilemap = tm;
                        break;
                    }
                }
            }

            // If still null, try a generic find (fallback)
            if (fogTilemap == null)
            {
                GameObject go = GameObject.Find("FogTilemap");
                if (go != null)
                    fogTilemap = go.GetComponent<Tilemap>();
            }
        }

        // Find player by tag if missing
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
        }

        // Finally setup the fog for the (new) scene
        TrySetupIfReady();
    }

    void TryAutoAssignReferences()
    {
        if (fogTilemap == null)
        {
            GameObject go = GameObject.Find("FogTilemap");
            if (go != null)
                fogTilemap = go.GetComponent<Tilemap>();
        }

        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
        }
    }

    void TrySetupIfReady()
    {
        if (fogTilemap == null)
        {
            Debug.LogWarning("FogOfWar: FogTilemap not found in scene (expected a GameObject named 'FogTilemap').");
            return;
        }

        SetupFogForCurrentScene();
    }

    void SetupFogForCurrentScene()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        bool disableFogHere = false;
        if (scenesWithoutFog != null)
        {
            foreach (string s in scenesWithoutFog)
            {
                if (!string.IsNullOrEmpty(s) && s == currentScene)
                {
                    disableFogHere = true;
                    break;
                }
            }
        }

        fogTilemap.gameObject.SetActive(!disableFogHere);
        enabled = !disableFogHere;

        if (disableFogHere) return;

        fogBounds = fogTilemap.cellBounds;

        for (int x = fogBounds.xMin; x < fogBounds.xMax; x++)
        {
            for (int y = fogBounds.yMin; y < fogBounds.yMax; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                if (persistRevealedTiles && persistedVisible.Contains(pos)) continue;
                fogTilemap.SetTile(pos, fogTile_Heavy);
            }
        }

        if (persistRevealedTiles && persistedVisible.Count > 0)
        {
            foreach (Vector3Int p in persistedVisible)
            {
                if (fogTilemap.cellBounds.Contains(p))
                    fogTilemap.SetTile(p, null);
            }
        }

        lastPlayerCell = (player != null) ? fogTilemap.WorldToCell(player.position) : Vector3Int.zero;
        UpdateFog();
    }

    void Update()
    {
        if (!enabled || fogTilemap == null || player == null) return;

        Vector3Int currentCell = fogTilemap.WorldToCell(player.position);
        if (currentCell != lastPlayerCell)
        {
            UpdateFog();
            lastPlayerCell = currentCell;
        }
    }

    void UpdateFog()
    {
        if (fogTilemap == null) return;

        Vector3Int playerCell = fogTilemap.WorldToCell(player.position);
        int r = visionRadius + 2;

        for (int x = -r; x <= r; x++)
        {
            for (int y = -r; y <= r; y++)
            {
                Vector3Int pos = lastPlayerCell + new Vector3Int(x, y, 0);
                if (!fogTilemap.cellBounds.Contains(pos)) continue;

                if (persistRevealedTiles && persistedVisible.Contains(pos)) continue;

                fogTilemap.SetTile(pos, fogTile_Heavy);
            }
        }

        for (int x = -visionRadius - 2; x <= visionRadius + 2; x++)
        {
            for (int y = -visionRadius - 2; y <= visionRadius + 2; y++)
            {
                Vector3Int pos = playerCell + new Vector3Int(x, y, 0);
                if (!fogTilemap.cellBounds.Contains(pos)) continue;

                int manhattanDistance = Mathf.Abs(x) + Mathf.Abs(y);

                if (manhattanDistance <= visionRadius)
                {
                    fogTilemap.SetTile(pos, null);
                    if (persistRevealedTiles) persistedVisible.Add(pos);
                }
                else if (manhattanDistance == visionRadius + 1)
                {
                    fogTilemap.SetTile(pos, fogTile_Light);
                }
                else if (manhattanDistance == visionRadius + 2)
                {
                    fogTilemap.SetTile(pos, fogTile_Medium);
                }
            }
        }
    }

    // Optional helper to clear persisted state
    public void ClearPersistedVisibility()
    {
        persistedVisible.Clear();
    }
}
