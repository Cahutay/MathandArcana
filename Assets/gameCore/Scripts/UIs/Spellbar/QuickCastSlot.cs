using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuickCastSlot : MonoBehaviour
{
    private SpellInstance QCSpell;
    [SerializeField] private Image spellIcon;
    [SerializeField] private TextMeshProUGUI cdText;
    [SerializeField] private Button quickCastButton;
    [SerializeField] private GameObject actionMenu;
    public void QCSetup(SpellInstance spellInstance)
    {
        QCSpell = spellInstance;
        if (spellInstance.spell != null && spellInstance.spell.icon != null)
        {
            spellIcon.sprite = spellInstance.spell.icon;
        }
        else
        {
            spellIcon.sprite = null;
            spellIcon.color = new Color(0, 0, 0, 0);
        }
        if (cdText != null)
        {
            if (!spellInstance.IsReady)
            {
                cdText.gameObject.SetActive(true);
                cdText.text = $"{Mathf.CeilToInt(spellInstance.currentCooldown)}";
                spellIcon.color = Color.gray;
            }
            else
            {
                cdText.gameObject.SetActive(false);
                spellIcon.color = Color.white;
            }
        }
        Debug.Log("QuickCastSlot setup with spell: " + spellInstance.spell?.spellName);
    }

    private void Awake()
    {
        if (quickCastButton != null)
            quickCastButton.onClick.AddListener(OnQuickCastPressed);
    }

    private void OnQuickCastPressed()
    {

        if (actionMenu.activeSelf)
        {
            actionMenu.SetActive(false);
        }

        if (QCSpell == null) return;

        if (SpellTargeting.Instance.IsQuickCasting)
        {
            SpellTargeting.Instance.CancelQuickCast();
            TileManager.Instance.ClearHighlight();
            return;
        }

        Vector3Int playerCell = TileManager.Instance.MainTilemap.WorldToCell(PlayerMovement.Instance.transform.position);
        TileManager.Instance.HighlightSpellTiles(playerCell, QCSpell.spell, null);
        SpellTargeting.Instance.BeginQuickCast(QCSpell);

    }
}
