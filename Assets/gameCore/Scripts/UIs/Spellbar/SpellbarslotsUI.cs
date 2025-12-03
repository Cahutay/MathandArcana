using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class SpellbarslotsUI : MonoBehaviour
{
    private SpellInstance spellInstance;
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI cooldownText;
    [SerializeField] private Button spButton;
    
    private Spellbar spellbar;
    Vector3Int targetCell;

    public void SpellbarSetup(SpellInstance data)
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
    private void OnEnable()
    {
        spellbar = Spellbar.spellbarInstance;
        targetCell = Spellbar.spellbarInstance.spellTarget;

    }
    private void Awake()
    {
      
        if (spButton != null)
            spButton.onClick.AddListener(OnCastPressed);
    }

    private void OnCastPressed()
    {
        spellbar.setSpell(spellInstance);
        SpellInstance currSpell = spellInstance;
        if (currSpell == null) return;      
        SpellTargeting.Instance.OnSkillTapped(currSpell);
    }
}