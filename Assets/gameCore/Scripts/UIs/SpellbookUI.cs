using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SpellbookUI : MonoBehaviour
{
    [SerializeField] GameObject spellPrefab;
    [SerializeField] Transform spellslot;

    [SerializeField] private QuickCastSlot quickCastslot;
    [SerializeField] PlayerSpellController playerSpellController;
    private List<SpellslotUI> spellbookSlots = new List<SpellslotUI>();
    private int spellbookSlot = 9; // Number of slots in the spellbook
    private int currentSpellpage = 0;
    public static SpellbookUI Instance { get; private set; }
    public UiTweening spellbooktween;
    [SerializeField] Image spellicon;
    [SerializeField] TextMeshProUGUI Damage;
    [SerializeField] TextMeshProUGUI Manacost;
    [SerializeField] TextMeshProUGUI spellname;

    private void Awake()
    {
        Instance = this;
    }
    private void OnEnable()
    {
        PlayerMovement.Instance.tileBlocked = true;
        StartCoroutine(delayMenuPopUp());

    }
    private void OnDisable()
    {
        PlayerMovement.Instance.tileBlocked = false;
        spellicon.sprite = null;
        spellicon.color = new Color(1, 1, 1, 0);
        spellname.text = "";
        Damage.text = "";;
        Manacost.text = "";

    }

    private IEnumerator delayMenuPopUp()
    {
        yield return null;
        spellbooktween = GetComponent<UiTweening>();
        spellbooktween.ShowMenuPopup();
        RefreshPage();
    }

    private void Start()
    {
        populateSpellbook();
    }


    public void populateSpellbook()
    {
        for (int i = 0; i < spellbookSlot; i++)
        {
            GameObject spellSlot = Instantiate(spellPrefab, spellslot);
            SpellslotUI slotUI = spellSlot.GetComponent<SpellslotUI>();
            slotUI.Setup(null);

            spellbookSlots.Add(slotUI);
        }

    }
    public void RefreshPage()
    {
        int startIndex = currentSpellpage * spellbookSlot;
        for (int i = 0; i < spellbookSlot; i++)
        {
            int spellIndex = startIndex + i;
            if (spellIndex < playerSpellController.spellInstances.Count)
            {
                spellbookSlots[i].Setup(playerSpellController.spellInstances[spellIndex]);
            }
            else
            {
                spellbookSlots[i].Setup(null);
            }
        }
    }

    public void Addspell(Spell newSpell)
    {
        playerSpellController.allSpells.Add(newSpell);
        playerSpellController.spellInstances.Add(new SpellInstance(newSpell));
        RefreshPage();
    }

    public void Nextpage()
    {
        Debug.Log("Total Spells: " + playerSpellController.allSpells.Count);
        if ((currentSpellpage + 1) * spellbookSlot < playerSpellController.allSpells.Count)
        {
            currentSpellpage++;
            RefreshPage();
        }
        else
        {
            Debug.Log("kapos sa spells par");
        }
    }
    public void setQCastSpell(SpellInstance QCSpell)
    {
        if (QCSpell == null)
        {
            Debug.Log("irror");
            return;
        }

        if (quickCastslot != null)
        {
            quickCastslot.QCSetup(QCSpell);
            playerSpellController.equippedSpellInstance = QCSpell;
            Debug.Log("mic chck" + QCSpell.spell.name);
        }
        Debug.Log("QuickCast spell set to: " + QCSpell.spell.spellName);

    }


    public void PreviousPage()
    {
        if (currentSpellpage > 0)
        {
            currentSpellpage--;
            RefreshPage();

        }
        else
        {
            Debug.Log("wag na umatras");
        }
    }

}
