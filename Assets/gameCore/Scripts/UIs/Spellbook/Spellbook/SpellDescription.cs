using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SpellDescription : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI spellNameText;
    [SerializeField] private TextMeshProUGUI spellDescText;
    [SerializeField] private Image spellTypeImage;
    [SerializeField] private Image elementicon;
    private SpellInstance selectedSpell;

    public void SetSelectedSpell(SpellInstance instance)
    {
        selectedSpell = instance;
        Debug.Log("You clicked on: " + selectedSpell.spell.spellName);
        Debug.Log("Spell Description: " + selectedSpell.spell.description);
        spellNameText.text = selectedSpell.spell.spellName;
        spellDescText.text = selectedSpell.spell.description;

        spellTypeImage.sprite = selectedSpell.spell.spelltype;
        elementicon.sprite = selectedSpell.spell.elementicon;
        spellTypeImage.preserveAspect = true;
    }
}
