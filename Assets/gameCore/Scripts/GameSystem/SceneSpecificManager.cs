using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneSpecificManager : MonoBehaviour
{
    [Header("Scene-Specific References")]
    [SerializeField] private TileManager tileManager;
    [SerializeField] private Vector3Int playerSpawnPoint = Vector3Int.zero;

    [Header("Options")]
    [Tooltip("Check this only in the very first scene (the one that has the persistent Player prefab).")]
    [SerializeField] private bool isFirstScene = false;

    private void Awake()
    {
        
#if UNITY_2023_1_OR_NEWER
        if (tileManager == null)
        {
            tileManager = Object.FindFirstObjectByType<TileManager>();
            if (tileManager == null)
                Debug.LogWarning("[SceneSpecificManager] No TileManager found in this scene!");
        }
#else
        if (tileManager == null)
        {
            tileManager = Object.FindObjectOfType<TileManager>();
            if (tileManager == null)
                Debug.LogWarning("[SceneSpecificManager] No TileManager found in this scene!");
        }
#endif
    }

    private void Start()
    {
        StartCoroutine(SetupAfterLoad());
    }

    private IEnumerator SetupAfterLoad()
    {

        yield return null;

        if (isFirstScene && PersistentGameManager.Instance == null)
        {
            Debug.LogWarning("[SceneSpecificManager] First scene but no PersistentGameManager found! " +
                             "Ensure your Player has the PersistentGameManager component.");
            yield break;
        }


        if (PersistentGameManager.Instance != null)
        {
            PositionPlayer();
        }
    }

   private void PositionPlayer()
{
    if (tileManager == null || tileManager.MainTilemap == null)
    {
        Debug.LogWarning("[SceneSpecificManager] Cannot position player — TileManager missing.");
        return;
    }

    var tilemap = tileManager.MainTilemap;
    var persistentPlayer = PersistentGameManager.Instance?.gameObject;

    if (persistentPlayer == null)
    {
        Debug.LogError("[SceneSpecificManager] No persistent player found! (PersistentGameManager.Instance is null)");
        return;
    }

    if (isFirstScene || playerSpawnPoint != Vector3Int.zero)
    {
        persistentPlayer.transform.position = tilemap.GetCellCenterWorld(playerSpawnPoint);
        Debug.Log($"[SceneSpecificManager] Positioned persistent player at: {playerSpawnPoint}");
    }

}

}
