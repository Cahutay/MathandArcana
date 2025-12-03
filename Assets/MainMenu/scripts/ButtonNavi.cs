using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class ButtonNavi : MonoBehaviour
{
    private static ButtonNavi _instance;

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

    public void Singleplayer()
    {
        StartCoroutine(StartGameFlow());
    }

    private IEnumerator StartGameFlow()
    {
        // STEP 1 — Load the tutorial scene
        AsyncOperation loadTut = SceneManager.LoadSceneAsync("Tutorial");
        while (!loadTut.isDone)
            yield return null;

        Debug.Log("[ButtonNavi] Tutorial loaded. Waiting for Game scene...");

        // STEP 2 — Wait until the active scene becomes "Game"
        while (SceneManager.GetActiveScene().name != "Game")
            yield return null;

        Debug.Log("[ButtonNavi] Game scene detected. Disabling blocker...");

        // STEP 3 — Disable blocker inside Game
        yield return null; // wait 1 frame to allow objects to initialize

        GameObject blocker = GameObject.Find("LoadingBlocker");
        if (blocker != null)
        {
            blocker.SetActive(false);
            Debug.Log("[ButtonNavi] LoadingBlocker disabled.");
        }
        else
        {
            Debug.LogWarning("[ButtonNavi] No LoadingBlocker found in Game.");
        }

        // STEP 4 — Done
        Destroy(gameObject);
    }

    public void Quit()
    {
        Application.Quit();
    }
}
