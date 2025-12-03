using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SpellSelectionUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject spellButtonPrefab;
    public Transform choicesContainer;
    public Image blocker;

    private System.Action<Spell> onSpellChosenCallback;
    public void ShowSpellChoices(List<Spell> spells, System.Action<Spell> callback)
    {
        onSpellChosenCallback = callback;
        gameObject.SetActive(true);
        blocker.gameObject.SetActive(true);

        foreach (Transform child in choicesContainer)
            Destroy(child.gameObject);

        foreach (var spell in spells)
        {
            GameObject btnObj = Instantiate(spellButtonPrefab, choicesContainer);
            Button btn = btnObj.GetComponent<Button>();

            TMP_Text nameText = btnObj.transform.Find("SpellName").GetComponent<TMP_Text>();
            Image icon = btnObj.transform.Find("Icon").GetComponent<Image>();
            TMP_Text desc = btnObj.transform.Find("SpellDescription").GetComponent<TMP_Text>();
            TMP_Text mptext = btnObj.transform.Find("Mp").GetComponent<TMP_Text>();
            TMP_Text dmgtext = btnObj.transform.Find("Dmg").GetComponent<TMP_Text>();


            if (nameText != null) nameText.text = spell.spellName;
            if (desc != null) desc.text = spell.description;
            if (mptext != null) mptext.text = Mathf.RoundToInt(spell.manaCost).ToString();
            if (dmgtext != null) dmgtext.text = Mathf.RoundToInt(spell.damage).ToString();
            if (icon != null && spell.icon != null) icon.sprite = spell.icon;

            btn.onClick.AddListener(() => ChooseSpell(spell));
        }
    }

    private void ChooseSpell(Spell spell)
    {
        Debug.Log($"Player chose: {spell.spellName}");
        Hide();
        onSpellChosenCallback?.Invoke(spell);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
         blocker.gameObject.SetActive(false);

    }
}
