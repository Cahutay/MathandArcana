
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;



public class ActionPanelScript : MonoBehaviour
{
    [SerializeField]
    private GameObject itemActionPanelButton;
    [SerializeField]
    private Transform buttonContainer;
    [SerializeField] private GameObject actionMenu;
    [SerializeField] private GameObject closeBlocker;
    private List<GameObject> currentActionPanelButtons = new List<GameObject>();


    // if any buttons is needed write it here, comment nalang ng needs
    public void GenerateActionPanel(List<(string label, UnityAction OnClick)> actions)
    {
        buttonClear();

        // If no actions exist, just hide and return
        if (actions == null || actions.Count == 0)
        {
            HideActionPanel();
            Debug.Log("No actions available — panel hidden");
            return;
        }

        foreach (var action in actions)
        {
            buttonGen(action.label, action.OnClick);
        }
    }

    // button to generate, pa comment ng need here.
    private void buttonGen(string buttonText, UnityAction onClick)
    {
        GameObject newButton = Instantiate(itemActionPanelButton, buttonContainer);
        newButton.GetComponentInChildren<TextMeshProUGUI>().text = buttonText;
        newButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            onClick?.Invoke();        // Run the provided function
            
            HideActionPanel();        // Hide the panel after using it
        });
        currentActionPanelButtons.Add(newButton);
    }

    private void buttonClear() { 
     foreach (var buttons in currentActionPanelButtons) {
            Destroy(buttons);
        }
        currentActionPanelButtons.Clear();
    }

    public void HideActionPanel()
    {
        actionMenu.SetActive(false);
        closeBlocker.SetActive(false);
        
    }
}
 