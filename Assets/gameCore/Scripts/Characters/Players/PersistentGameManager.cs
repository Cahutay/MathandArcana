using UnityEngine;
using UnityEngine.SceneManagement;

public class PersistentGameManager : MonoBehaviour
{
    public static PersistentGameManager Instance { get; private set; }
    
    [Header("References that persist")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private PlayerSpellController playerSpellController;
    
    private void Awake()
{
    if (Instance == null)
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    else
    {

        Destroy(gameObject);
        return;
    }
}
    
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"Scene loaded: {scene.name}");
        
        RepositionPlayerOnTilemap();
        UpdateSceneReferences();
    }
    
    private void RepositionPlayerOnTilemap()
    {
        if (TileManager.Instance != null && TileManager.Instance.MainTilemap != null)
        {
            var tilemap = TileManager.Instance.MainTilemap;
            Vector3Int currentCell = tilemap.WorldToCell(transform.position);
            
            if (tilemap.HasTile(currentCell))
            {
                transform.position = tilemap.GetCellCenterWorld(currentCell);
            }
            else
            {
                transform.position = tilemap.GetCellCenterWorld(Vector3Int.zero);
            }
            
            Debug.Log($"Player repositioned at: {transform.position}");
        }
    }
    
    private void UpdateSceneReferences()
    {
        if (playerMovement != null)
        {
            var tilemapField = typeof(PlayerMovement).GetField("tilemap", 
                System.Reflection.BindingFlags.NonPublic | 
                System.Reflection.BindingFlags.Instance);
            
            if (tilemapField != null && TileManager.Instance != null)
            {
                tilemapField.SetValue(playerMovement, TileManager.Instance.MainTilemap);
                Debug.Log("Updated PlayerMovement tilemap reference");
            }
        }
        
        UpdateCameraTarget();
    }
    
    private void UpdateCameraTarget()
    {
        var mainCam = Camera.main;
        if (mainCam != null)
        {
            var cameraComponents = mainCam.GetComponents<MonoBehaviour>();
            foreach (var component in cameraComponents)
            {
                var targetField = component.GetType().GetField("target", 
                    System.Reflection.BindingFlags.Public | 
                    System.Reflection.BindingFlags.NonPublic | 
                    System.Reflection.BindingFlags.Instance);
                
                if (targetField != null && targetField.FieldType == typeof(Transform))
                {
                    targetField.SetValue(component, transform);
                    Debug.Log("Camera target updated to persistent player");
                    return;
                }
            }
        }
    }
}