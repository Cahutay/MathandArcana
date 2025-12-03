using NUnit.Framework;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;   
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SpellslotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI cooldownText;
    
    public GameObject actionMenu;
    public GameObject closeBlocker;
    public GameObject actionMenuGrp;
    private static GameObject currentlyOpenMenu = null;
    private GameObject modifyPanel;
    private SpellbookModify spellbookModify;
    private SpellInstance spellInstance;
    private SpellbookUI spellbookUI;
    void Start()
    {
        spellbookUI = SpellbookUI.Instance;
        if (spellbookUI == null)
        {
            Debug.LogError("spelbookala");
        }

    }
    void Awake()
    {
        actionMenu = UIManager.Instance.actionMenu;
        closeBlocker = UIManager.Instance.closeBlocker;
        actionMenuGrp = UIManager.Instance.SBslotpanelGrp;
        modifyPanel = GameObject.FindWithTag("modifyPanel");
        spellbookModify = modifyPanel.GetComponent<SpellbookModify>();

    }
    public void Setup(SpellInstance data)
    {
        spellInstance = data;
        if (data != null && data.spell.icon != null)
        {
            iconImage.sprite = data.spell.icon;
            iconImage.color = Color.white; 
        }
        else
        {
            iconImage.sprite = null; 
            iconImage.color = new Color(0, 0, 0, 0); 
        }
        if (cooldownText != null)
        {
            if (data != null && !data.IsReady)
            {
                cooldownText.gameObject.SetActive(true);
                cooldownText.text = $"{Mathf.CeilToInt(data.currentCooldown)}";
            }
            else
            {
                cooldownText.gameObject.SetActive(false);
                cooldownText.text = "";
            }
        }

       
        
    }
    // spellbook panel
    public void OnPointerClick(PointerEventData eventData)
    {
        SpellDescription display = Object.FindAnyObjectByType<SpellDescription>();
        if (display != null)
        {
            display.SetSelectedSpell(spellInstance);
        }

        if (currentlyOpenMenu == actionMenu && actionMenu.activeSelf)
        {
            actionMenu.SetActive(false);
            closeBlocker.SetActive(false);
            currentlyOpenMenu = null;
            return;
        }
        actionMenu.transform.position = eventData.position + new Vector2(80f, 0f);
        actionMenuGrp.SetActive(true);
        actionMenu.SetActive(true);
        closeBlocker.SetActive(true);
        currentlyOpenMenu = actionMenu;

        // Populate the action menu
        var panelScript = actionMenu.GetComponent<ActionPanelScript>();
        
        if (panelScript != null)
        {
            List<(string, UnityAction)> actions = new List<(string, UnityAction)>();
            
            actions.Add(("QuickCast", () => spellbookUI.setQCastSpell(spellInstance)));
            actions.Add(("Modify", () => spellbookModify.setspellModify(spellInstance)));
            panelScript.GenerateActionPanel(actions);   
        }

        Debug.Log("clicked: " + spellInstance.spell.name);
    }


}
