using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.Tilemaps;

public class PersistentObjectsManager : MonoBehaviour
{
    public static PersistentObjectsManager Instance { get; private set; }

    [Header("Persistent Objects")]
    [Tooltip("Drag GameObjects you want to persist (like Player, UIManager, AudioManager, etc.)")]
    [SerializeField] private List<GameObject> persistentObjects = new List<GameObject>();

    private readonly Dictionary<string, GameObject> persistentLookup = new Dictionary<string, GameObject>();

    private bool hasInitializedFirstScene = false; // 👈 NEW FLAG

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Keep all persistent objects
            foreach (var obj in persistentObjects)
            {
                if (obj == null) continue;

                if (obj.transform.parent != null)
                    obj.transform.SetParent(null);

                DontDestroyOnLoad(obj);

                if (!persistentLookup.ContainsKey(obj.name))
                    persistentLookup.Add(obj.name, obj);

                Debug.Log($"[PersistentObjectsManager] Keeping {obj.name} persistent.");
            }

            SceneManager.sceneLoaded += HandleSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Destroy duplicate scene versions of persistent objects
        foreach (var kvp in persistentLookup)
        {
            string objName = kvp.Key;
            GameObject persistentObj = kvp.Value;

            foreach (var rootObj in scene.GetRootGameObjects())
            {
                if (rootObj.name == objName && rootObj != persistentObj)
                {
                    Debug.LogWarning($"[PersistentObjectsManager] Destroying duplicate '{objName}' in scene '{scene.name}'");
                    Destroy(rootObj);
                }
            }
        }

        // Apply scene setup AFTER first load
        StartCoroutine(SetupAfterSceneLoad());
    } 

    private IEnumerator SetupAfterSceneLoad()
    {
        yield return null; // Wait for scene initialization (TileManager, camera, etc.)

        TileManager tileManager = FindTileManager();
        if (tileManager == null)
        {
            Debug.LogWarning("[PersistentObjectsManager] No TileManager found in this scene.");
            yield break;
        }
        // ✅ Only reposition player if this is NOT the first scene
        if (hasInitializedFirstScene)
        {
            RepositionPlayer(tileManager);
        }
        else
        {
            Debug.Log("[PersistentObjectsManager] First scene detected — keeping player start position.");
            hasInitializedFirstScene = true;
        }

        // Refresh scene references (camera, etc.)
        PersistentGameManager.Instance?.SendMessage("UpdateSceneReferences", SendMessageOptions.DontRequireReceiver);
    }

    private TileManager FindTileManager()
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<TileManager>();
#else
        return Object.FindObjectOfType<TileManager>();
#endif
    }

    // -------------------------------------------------------------------------
    // PLAYER SPAWN LOGIC BASED ON PORTAL TILE DATA
    // -------------------------------------------------------------------------
    private void RepositionPlayer(TileManager tileManager)
    {
        if (PersistentGameManager.Instance == null) return;

        var player = PersistentGameManager.Instance.gameObject;
        var mainTilemap = tileManager.MainTilemap;
        if (mainTilemap == null) return;

        if (LastPortalData.HasSpawnData)
        {
            Vector3Int spawnCell = LastPortalData.offsetSpawn != Vector3Int.zero ? LastPortalData.offsetSpawn : LastPortalData.SpawnPoint;
            player.transform.position = mainTilemap.GetCellCenterWorld(spawnCell);
            Debug.Log($"[PersistentObjectsManager] Player positioned at portal-defined spawn point {spawnCell}");
            
            // Only clear spawn data, not boss data (boss data is cleared by EnemyManager after spawning)
            LastPortalData.ClearSpawnData();
        }
        else
        {
            Debug.Log("[PersistentObjectsManager] No portal spawn data; keeping player's current position.");
        }
    }

    // -------------------------------------------------------------------------
    // API TO RECORD PORTAL DATA BEFORE SCENE CHANGE
    // -------------------------------------------------------------------------
    public static class LastPortalData
    {

        public static bool HasSpawnData { get; private set; }
        public static Vector3Int SpawnPoint { get; private set; }
        public static int DRseed { get; set; }
        public static Vector3Int offsetSpawn { get; private set; }
        
        // Boss portal data
        public static bool IsBossPortal { get; private set; }
        public static EnemyDataSO BossData { get; private set; }
        
        public static void SetSpawn(Vector3Int point)
        {
            HasSpawnData = true;
            SpawnPoint = point;
        }
        public static void SetOffsetSpawn(Vector3Int point, int side)
        {
            Vector3Int offset = Vector3Int.zero;
            switch (side)
            {
                case 0: offset = new Vector3Int(0, 1, 0); break;
                case 1: offset = new Vector3Int(0, -1, 0); break;
                case 2: offset = new Vector3Int(1, 0, 0); break;
                case 3: offset = new Vector3Int(-1, 0, 0); break;
            }
            offsetSpawn = point + offset;
        }
        
        public static void SetBossData(EnemyDataSO bossData)
        {
            IsBossPortal = true;
            BossData = bossData;
        }
        
        public static void ClearBossData()
        {
            IsBossPortal = false;
            BossData = null;
        }
        
        public static void ClearSpawnData()
        {
            HasSpawnData = false;
            SpawnPoint = Vector3Int.zero;
            offsetSpawn = Vector3Int.zero;
        }

        public static void Clear()
        {
            HasSpawnData = false;
            SpawnPoint = Vector3Int.zero;
            offsetSpawn = Vector3Int.zero;
            DRseed = 0;
            IsBossPortal = false;
            BossData = null;
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    public List<GameObject> PersistentObjects => persistentObjects;
    public void ClearAll()
    {
        persistentObjects.Clear();
        persistentLookup.Clear();
    }
}
