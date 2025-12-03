using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class MainMenuSaveLoader : MonoBehaviour
{
    private static MainMenuSaveLoader _instance;

    private void Awake()
    {
        // Persistent singleton
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void Continue()
    {
        StartCoroutine(LoadGameRoutine());
    }

    private IEnumerator LoadGameRoutine()
    {
        // 1. Load the Game scene FIRST
        AsyncOperation loadGame = SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
        while (!loadGame.isDone)
            yield return null;

        yield return null; // one frame

        // 2. Locate loading screen UI
        GameObject loadingCanvas = GameObject.Find("LoadingCanvas");
        Slider loadingBar = null;

        if (loadingCanvas != null)
        {
            loadingCanvas.SetActive(true);
            loadingBar = loadingCanvas.GetComponentInChildren<Slider>(true);
        }

        // 3. Load saved player data
        PlayerData data = SaveSystem.LoadPlayer();
        if (data == null)
        {
            Debug.LogWarning("No save found!");
            yield break;
        }

        // 4. Begin loading the saved scene
        AsyncOperation loadSaveScene = SceneManager.LoadSceneAsync(data.currentScene, LoadSceneMode.Single);
        loadSaveScene.allowSceneActivation = false; // control final activation

        // 5. Smooth reactive progress bar + minimum load time
        float minLoadTime = 3f;
        float timer = 0f;
        float fillSpeed = 1.5f;
        float targetProgress = 0f;

        while (!loadSaveScene.isDone)
        {
            timer += Time.deltaTime;

            // Unity async loading maxes at 0.9 until ready to activate
            targetProgress = Mathf.Clamp01(loadSaveScene.progress / 0.9f);

            // Smooth progress bar animation
            if (loadingBar != null)
                loadingBar.value = Mathf.MoveTowards(loadingBar.value, targetProgress, Time.deltaTime * fillSpeed);

            // Wait until both scene is ready and min time has passed
            if (loadSaveScene.progress >= 0.9f && timer >= minLoadTime)
                break;

            yield return null;
        }

        // Force the bar to reach 100% smoothly
        while (loadingBar != null && loadingBar.value < 1f)
        {
            loadingBar.value = Mathf.MoveTowards(loadingBar.value, 1f, Time.deltaTime * fillSpeed);
            yield return null;
        }

        // Allow final activation of scene
        loadSaveScene.allowSceneActivation = true;
        while (!loadSaveScene.isDone)
            yield return null;

        // Set active scene
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(data.currentScene));

        // Restore player state
        PlayerDataManager.Instance.RestorePlayerData(data);


        if (loadingCanvas != null)
            loadingCanvas.SetActive(false);

        Debug.Log("Loaded save: " + data.currentScene);

        Destroy(gameObject);
    }



        public void Newgame()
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

        GameObject blocker = GameObject.Find("LoadingCanvas");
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
        Destroy(this.gameObject);
    }
    public void Quit()
    {
        Application.Quit();
    }
}
