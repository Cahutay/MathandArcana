using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class AutoLoadAfterScene : MonoBehaviour
{
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (PendingLoad.data != null)
        {
            // start a coroutine to wait until persistent Player & tilemap are ready
            StartCoroutine(DeferredRestore());
        }
    }

    private IEnumerator DeferredRestore()
    {
        // Wait until PlayerDataManager.Instance exists and PlayerResources exists and TileManager.MainTilemap exists
        float timeout = 3f;
        float t = 0f;

        while (PendingLoad.data != null && (PlayerDataManager.Instance == null || TileManager.Instance == null || TileManager.Instance.MainTilemap == null))
        {
            yield return null;
            t += Time.deltaTime;
            if (t > timeout)
                break; // give up after a bit so we don't hang forever
        }

        if (PendingLoad.data == null)
        {
            Debug.LogWarning("[AutoLoadAfterScene] No pending data to restore (it may have been consumed).");
            yield break;
        }

        if (PlayerDataManager.Instance == null)
        {
            Debug.LogError("[AutoLoadAfterScene] PlayerDataManager.Instance not found - cannot restore.");
            yield break;
        }

        Debug.Log("[AutoLoadAfterScene] Restoring pending save now...");
        PlayerDataManager.Instance.RestorePlayerData(PendingLoad.data);
        PendingLoad.data = null;
    }
}
