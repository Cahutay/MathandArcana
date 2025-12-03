using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class MM_UIManager : MonoBehaviour
{
    public GameObject mainMenu;
    public GameObject settingsMenu;

    public void ShowSettings()
    {
        StartCoroutine(SwitchToSettings());
    }

    public void ShowMainMenu()
    {
        StartCoroutine(SwitchToMainMenu());
    }

    IEnumerator SwitchToSettings()
    {
        yield return null; // wait one frame for pointer-up to register
        EventSystem.current.SetSelectedGameObject(null);
        mainMenu.SetActive(false);
        settingsMenu.SetActive(true);
    }
    
    IEnumerator SwitchToMainMenu()
    {
        yield return null; // wait one frame for pointer-up to register
        EventSystem.current.SetSelectedGameObject(null);
        settingsMenu.SetActive(false);
        mainMenu.SetActive(true);
    }   
}
