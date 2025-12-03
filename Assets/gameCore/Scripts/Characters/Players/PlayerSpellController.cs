using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Linq;
public class PlayerSpellController : MonoBehaviour
{
    public List<SpellInstance> spellInstances = new List<SpellInstance>();
    public SpellInstance equippedSpellInstance;

    [SerializeField] public Transform spellCastPointL;
    [SerializeField] public Transform spellCastPointR;
    [SerializeField] public List<Spell> initialSpells;
    public List<Spell> allSpells = new List<Spell>();

    private Tilemap tilemap => TileManager.Instance.MainTilemap;
    [SerializeField] public SpellEffectManager spellEffectManager;
    [SerializeField] private SpellDatabase spellDatabase;

    private PlayeranimController animcontroller;
    private PlayerResources playerResources;
    [SerializeField] private GameObject targetMarker; 
    private Vector3Int? currentTargetTile = null;

    void Awake()
    {
        // Start with just initial/basic spells learned
        foreach (Spell spell in initialSpells)
        {
            spellInstances.Add(new SpellInstance(spell));
        }

        // Load all spells from database for lookup (includes all tiers)
        if (spellDatabase != null)
        {
            allSpells = new List<Spell>(spellDatabase.allSpells);
        }
        else
        {
            Debug.LogWarning("SpellDatabase not assigned in PlayerSpellController!");
        }

        Spellbar.spellbarInstance?.InitializeSpellbar(spellInstances);
    }

    void Start()
    {
        animcontroller = GetComponent<PlayeranimController>();
        playerResources = GetComponent<PlayerResources>();
    }

        public bool LearnNewSpell(Spell newSpell)
    {
        if (newSpell == null)
        {
            Debug.LogWarning("[PlayerSpellController] LearnNewSpell called with null.");
            return false;
        }

        // Already known?
        if (spellInstances.Any(si => si.spell == newSpell))
        {
            Debug.Log($"[PlayerSpellController] Player already knows {newSpell.spellName}.");
            return false;
        }

        // Add instance
        SpellInstance instance = new SpellInstance(newSpell);
        spellInstances.Add(instance);

        // Update Spellbar UI (add single slot)
        if (Spellbar.spellbarInstance != null)
        {
            Spellbar.spellbarInstance.AddSpellInstance(instance);
        }
        else
        {
            Debug.LogWarning("[PlayerSpellController] Spellbar.Instance is null when adding new spell. Make sure Spellbar exists in scene.");
        }

        // Update Spellbook UI
        SpellbookUI.Instance?.RefreshPage();

        Debug.Log($"[PlayerSpellController] Learned new spell: {newSpell.spellName}");
        return true;
    }


    public bool CanCastQuickSpell(Vector3Int targetCell)
    {
        if (equippedSpellInstance == null) return false;
        if (!equippedSpellInstance.IsReady) return false;

        // Check mana via PlayerResources
        if (playerResources == null || !playerResources.HasEnoughMana((int)equippedSpellInstance.spell.manaCost))
            return false;

        Vector3Int playerCell = tilemap.WorldToCell(transform.position);
        int distance = Mathf.Max(
            Mathf.Abs(targetCell.x - playerCell.x),
            Mathf.Abs(targetCell.y - playerCell.y)
        );

        var spell = equippedSpellInstance.spell;
        switch (spell.spellType)
        {
            case SpellType.Straight:
                return distance <= spell.straightRange;

            case SpellType.TileSpecific:
                return spell.tileCastTargetempty;
            case SpellType.AoE:
                if (spell.selfAoE)
                {
                    return distance <= spell.AoELength;
                }
                else
                {
                    if (distance > spell.tileCastedReach)
                    {
                        Debug.Log("AoE out of reach");
                        return false;
                    }      
                    Vector3 worldPos = tilemap.GetCellCenterWorld(targetCell);
                    bool hasEnemy = Physics2D.OverlapPoint(worldPos, LayerMask.GetMask("Enemy")) != null;
                    return hasEnemy;
                }

        }

        return false;
    }

    public void TryCastQuickSpell(Vector3Int targetCell)
    {
        Debug.Log("Trying to cast spell at " + targetCell);
        if (!CanCastQuickSpell(targetCell)) return;

        // Deduct mana through PlayerResources
        playerResources.TryUseMana((int)equippedSpellInstance.spell.manaCost);

        Debug.Log("Casting spell: " + equippedSpellInstance.spell.spellName + " at " + targetCell);
        StartCoroutine(CastSpellSequence(targetCell));
    }

    private IEnumerator CastSpellSequence(Vector3Int targetCell)
    {
        ShowTargetMarker(targetCell);
        PlayerMovement.Instance.inputBlocked = true;
        animcontroller.isCasting();

        Vector3Int playerCell = tilemap.WorldToCell(transform.position);
        animcontroller.straightCast(targetCell, playerCell, equippedSpellInstance.spell.element);

        yield return new WaitForSeconds(0.8f);

        if (equippedSpellInstance.spell.muzzleFirePrefab != null)
            callVFXmuzzlefire();

        equippedSpellInstance.spell.behavior.Cast(gameObject, targetCell, tilemap, equippedSpellInstance, spellEffectManager);
        equippedSpellInstance.StartCooldown();

        yield return new WaitForSeconds(equippedSpellInstance.spell.castTime + 1.2f);
        equippedSpellInstance.isModified = false;
        animcontroller.isIdle();
        TurnManager.Instance.EndPlayerTurn();
        HideTargetMarker();
    }
    
    private void ShowTargetMarker(Vector3Int tilePos)
    {
        if (targetMarker == null) return;

        // Convert tile position to world position (center of tile)
        Vector3 worldPos = TileManager.Instance.MainTilemap.GetCellCenterWorld(tilePos);
        targetMarker.transform.position = worldPos;

        targetMarker.SetActive(true);
        currentTargetTile = tilePos;
    }

    private void HideTargetMarker()
    {
        if (targetMarker == null) return;

        targetMarker.SetActive(false);
        currentTargetTile = null;
    }

    public void TickAllCooldowns()
    {
        foreach (var instance in spellInstances)
            instance.TickCooldown();
    }

    public void callVFXmuzzlefire()
    {
        if (animcontroller.sr.flipX)
        {
            GameObject muzzleFireVFXR = Instantiate(equippedSpellInstance.spell.muzzleFirePrefab, spellCastPointR.position, Quaternion.identity);
            SpriteRenderer vfxSrR = muzzleFireVFXR.GetComponent<SpriteRenderer>();
            vfxSrR.flipX = true;
            Animator vfxCtrlR = muzzleFireVFXR.GetComponent<Animator>();
            float duration = vfxCtrlR.GetCurrentAnimatorStateInfo(0).length;
            Destroy(muzzleFireVFXR, duration);
        }
        else
        {
            GameObject muzzleFireVFX = Instantiate(equippedSpellInstance.spell.muzzleFirePrefab, spellCastPointL.position, Quaternion.identity);
            Animator vfxCtrl = muzzleFireVFX.GetComponent<Animator>();
            float duration = vfxCtrl.GetCurrentAnimatorStateInfo(0).length;
            Destroy(muzzleFireVFX, duration);
        }
    }
}
