using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class SettingsNavigation : MonoBehaviour
{
    private static SettingsNavigation _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void GoBackToMenu()
    {
        StartCoroutine(GoBackRoutine());
    }

    private IEnumerator GoBackRoutine()
    {
        // 1. Destroy PersistentGameManager if it exists
        if (PersistentGameManager.Instance != null)
        {
            Destroy(PersistentGameManager.Instance.gameObject);
            Debug.Log("[SettingsNavigation] Destroyed PersistentGameManager");
        }

        // 2. Destroy objects tracked by PersistentObjectsManager
        if (PersistentObjectsManager.Instance != null)
        {
            List<GameObject> persistentObjs = new List<GameObject>(PersistentObjectsManager.Instance.PersistentObjects);
            foreach (var obj in persistentObjs)
            {
                if (obj != null)
                {
                    Destroy(obj);
                    Debug.Log("[SettingsNavigation] Destroyed persistent object: " + obj.name);
                }
            }

            // Clear the manager's dictionary to prevent it from keeping references
            PersistentObjectsManager.Instance.ClearAll();
            Destroy(PersistentObjectsManager.Instance.gameObject);
            Debug.Log("[SettingsNavigation] Destroyed PersistentObjectsManager");

            GameObject playerDataManager = GameObject.Find("PlayerDataManager");
            GameObject sceneloader = GameObject.Find("SceneLoader");
            if (playerDataManager != null && sceneloader != null)
            {
                Destroy(playerDataManager);
                Destroy(sceneloader);
                Debug.Log("[SettingsNavigation] Destroyed PlayerDataManager and SceneLoader");
            }
        }

        // Wait one frame to ensure objects are destroyed
        yield return null;

        // 3. Load MainMenu
        Debug.Log("loading main menu");
        AsyncOperation loadMenu = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        while (!loadMenu.isDone)
            yield return null;

        // 4. Destroy this loader
        Destroy(gameObject);
    }
}
