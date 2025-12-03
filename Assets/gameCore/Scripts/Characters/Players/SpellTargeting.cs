using UnityEngine;
using UnityEngine.Tilemaps;

public class SpellTargeting : MonoBehaviour
{
    [SerializeField] private GameObject confirmButton;
    [SerializeField] private GameObject cancelButton;   
    private confirmCastBtn confirmBtnAnimator;
    public static SpellTargeting Instance { get; private set; }
    private SpellInstance currentSpell;
    private Vector3Int? selectedCell;

    public bool IsQuickCasting { get; private set; }

    private void Awake()
    { 
        Instance = this;
        
        if (confirmButton != null)
        {
            confirmBtnAnimator = confirmButton.GetComponent<confirmCastBtn>();
            if (confirmBtnAnimator == null)
            {
                Debug.LogError("confirmButton is missing confirmCastBtn component!");
            }
        }
        else
        {
            Debug.LogError("confirmButton is not assigned in SpellTargeting!");
        }
    }

    public void BeginTargeting(SpellInstance spell)
    {
        currentSpell = spell;
        selectedCell = null;
        Vector3Int playerCell = TileManager.Instance.MainTilemap.WorldToCell(PlayerMovement.Instance.transform.position);
        TileManager.Instance.HighlightSpellTiles(playerCell, currentSpell.spell, null);
    }

    public void OnTileTapped(Vector3Int cell)
    {
        // IMPORTANT: Add null check to prevent errors
        if (currentSpell == null)
        {
            Debug.LogWarning("OnTileTapped called but no spell is active!");
            return;
        }

        if (currentSpell.spell == null)
        {
            Debug.LogError("currentSpell.spell is null!");
            return;
        }
        
        selectedCell = cell;
        
        // Safe null checks
        if (PlayerMovement.Instance == null || TileManager.Instance == null)
        {
            Debug.LogError("PlayerMovement or TileManager Instance is null!");
            return;
        }
        
        Tilemap mainTilemap = TileManager.Instance.MainTilemap;
        if (mainTilemap == null)
        {
            Debug.LogError("MainTilemap is null!");
            return;
        }
        
        Vector3Int playerCell = mainTilemap.WorldToCell(PlayerMovement.Instance.transform.position);
        TileManager.Instance.HighlightSpellTiles(playerCell, currentSpell.spell, cell);
        
        // Set confirm button element
        if (confirmBtnAnimator != null)
        {
            if (currentSpell.isModified)
                confirmBtnAnimator.setConfirmbtnElement(currentSpell.spell.element, true);
            else
                confirmBtnAnimator.setConfirmbtnElement(currentSpell.spell.element, false);
        }
            
        if (confirmButton != null)
            confirmButton.SetActive(true);
    }
    
    public void BeginQuickCast(SpellInstance spell)
    {
        IsQuickCasting = true;
        BeginTargeting(spell);
    }
    
    public void BeginSpellbarCast(SpellInstance spell, Vector3Int targetCell)
    {
        IsQuickCasting = true;
        currentSpell = spell;
        selectedCell = targetCell;

        confirmButton.SetActive(true);
    }
    
    public void OnSkillTapped(SpellInstance spell)
    {
        currentSpell = spell;
        Vector3Int playerCell = TileManager.Instance.MainTilemap.WorldToCell(PlayerMovement.Instance.transform.position);
        
        if (currentSpell.isModified)
            confirmBtnAnimator.setConfirmbtnElement(currentSpell.spell.element, true);
        else if(!currentSpell.isModified)
            confirmBtnAnimator.setConfirmbtnElement(currentSpell.spell.element, false);
            
        TileManager.Instance.HighlightSpellTiles(playerCell, currentSpell.spell, selectedCell);
    }
    
    public void CancelQuickCast()
    {
        confirmButton.SetActive(false);
        cancelButton.SetActive(false);
        CancelTargeting(); 
    }

    public void ConfirmCast()
    {
        if (selectedCell.HasValue && currentSpell != null)
        {
            PlayerMovement.Instance.playerSpellController.TryCastQuickSpell(selectedCell.Value);
            TileManager.Instance.ClearHighlight();
            selectedCell = null;
            CancelQuickCast();
        }
    }
    
    public void CancelTargeting()
    {
        TileManager.Instance.ClearHighlight();
        currentSpell = null;
        selectedCell = null;
        IsQuickCasting = false;
    }
}