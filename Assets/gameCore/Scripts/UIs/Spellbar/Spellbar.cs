using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public class Spellbar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerSpellController playerSpellController;
    [SerializeField] private GameObject spellbarSlotPrefab;
    [SerializeField] private Transform spellbarslotTarget;
    [SerializeField] private GameObject spellbarUI;
    [SerializeField] private GameObject blocker;
    [SerializeField] private GameObject cancelbutton;

    private List<SpellInstance> spellInstances = new List<SpellInstance>();
    private List<SpellbarslotsUI> spellbarSlots = new List<SpellbarslotsUI>();

    public static Spellbar spellbarInstance { get; private set; }

    public Vector3Int spellTarget;
    private SpellTargeting spellTargeting => SpellTargeting.Instance;

    private void Awake()
    {
        if (spellbarInstance != null && spellbarInstance != this)
            Debug.LogWarning("[Spellbar] Multiple Spellbar instances detected.");
        spellbarInstance = this;
    }

    void Start()
    {
        if (playerSpellController == null)
            playerSpellController = Object.FindFirstObjectByType<PlayerSpellController>();

        // Use player's current learned list if available
        if (playerSpellController != null)
            spellInstances = playerSpellController.spellInstances;

        // populate UI
        PopulateSpellbar();
    }

    public void openSpellbar(Vector3Int target)
    {
        blocker.SetActive(true);
        spellbarUI.SetActive(true);
        cancelbutton.SetActive(true);
        spellTarget = target;
        spellTargeting.BeginSpellbarCast(null, spellTarget);
        RefreshSpellbar();
        PlayerMovement.Instance.tileBlocked = true;
        PlayerMovement.Instance.actionMenu.SetActive(false);
    }

    private void PopulateSpellbar()
    {
        // Clear existing slots first
        foreach (var slot in new List<SpellbarslotsUI>(spellbarSlots))
        {
            if (slot != null)
                Destroy(slot.gameObject);
        }
        spellbarSlots.Clear();

        if (spellInstances == null || spellInstances.Count == 0)
        {
            Debug.Log("[Spellbar] No spells to populate the spellbar.");
            return;
        }

        Debug.Log("[Spellbar] Populating spellbar with " + spellInstances.Count + " spells.");

        foreach (SpellInstance spellInstance in spellInstances)
        {
            GameObject spellbarSlot = Instantiate(spellbarSlotPrefab, spellbarslotTarget);
            SpellbarslotsUI slotUI = spellbarSlot.GetComponent<SpellbarslotsUI>();
            if (slotUI != null)
            {
                slotUI.SpellbarSetup(spellInstance);
                spellbarSlots.Add(slotUI);
            }
            else
            {
                Debug.LogWarning("[Spellbar] spellbarSlotPrefab missing SpellbarslotsUI component.");
                Destroy(spellbarSlot);
            }
        }
    }

    /// <summary>
    /// Adds a single SpellInstance to the bar at runtime (no full re-populate).
    /// </summary>
    public void AddSpellInstance(SpellInstance instance)
    {
        if (instance == null)
        {
            Debug.LogWarning("[Spellbar] AddSpellInstance called with null.");
            return;
        }

        // Ensure internal list matches player's (for safety)
        if (!spellInstances.Contains(instance))
            spellInstances.Add(instance);

        // Create new UI slot
        GameObject spellbarSlot = Instantiate(spellbarSlotPrefab, spellbarslotTarget);
        SpellbarslotsUI slotUI = spellbarSlot.GetComponent<SpellbarslotsUI>();
        if (slotUI != null)
        {
            slotUI.SpellbarSetup(instance);
            spellbarSlots.Add(slotUI);
        }
        else
        {
            Debug.LogWarning("[Spellbar] spellbarSlotPrefab missing SpellbarslotsUI component on AddSpellInstance.");
            Destroy(spellbarSlot);
        }
    }

    public void RefreshSpellbar()
    {
        // If more instances than slots, create missing slots
        for (int i = spellbarSlots.Count; i < spellInstances.Count; i++)
        {
            GameObject spellbarSlot = Instantiate(spellbarSlotPrefab, spellbarslotTarget);
            SpellbarslotsUI slotUI = spellbarSlot.GetComponent<SpellbarslotsUI>();
            if (slotUI != null)
                spellbarSlots.Add(slotUI);
            else
                Destroy(spellbarSlot);
        }

        // Update slot visuals for available pairs
        for (int i = 0; i < spellbarSlots.Count; i++)
        {
            if (i < spellInstances.Count)
                spellbarSlots[i].SpellbarSetup(spellInstances[i]);
            else
                spellbarSlots[i].SpellbarSetup(null); // clear empty slots
        }
    }

    /// <summary>
    /// Called by PlayerSpellController at Awake to initially populate the bar.
    /// </summary>
    public void InitializeSpellbar(List<SpellInstance> spells)
    {
        if (spells == null) spells = new List<SpellInstance>();
        spellInstances = spells;
        PopulateSpellbar();
    }

    public void setSpell(SpellInstance spell)
    {
        playerSpellController.equippedSpellInstance = spell;
        Debug.Log("equipped spell from spellbar:" + playerSpellController.equippedSpellInstance?.spell?.spellName);
    }

    public void closeSpellbar()
    {
        PlayerMovement.Instance.tileBlocked = false;
        blocker.SetActive(false);
        spellbarUI.SetActive(false);
        cancelbutton.SetActive(false);
        spellTargeting.CancelQuickCast();
    }
}
