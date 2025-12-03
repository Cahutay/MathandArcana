using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

public class inventoryTab : MonoBehaviour
{
    [SerializeField] GameObject invpanel;
    [SerializeField] GameObject invslot;
    [SerializeField] Image imgbtn;
    [SerializeField] Vector2 invBtnActive, invBtnInactive;
    [SerializeField] Transform slotTarget;
    [SerializeField] PlayerInventory playerInventory;
    public PlayerInventory PlayerInventory => playerInventory;
    [SerializeField] GameObject itemHolderPrefab;
    public bool CancelNextRefresh = false;
    public List<itemHolder> itemsInModifySlots = new List<itemHolder>();
    public List<inventorySlots> slotReferences = new List<inventorySlots>();

    public static inventoryTab Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        InitializeSlots(22);
        RefreshInventory();
    }

    // --- UI Toggle ---
    public void openInv(bool btn)
    {
        bool isActive = invpanel.activeSelf;
        invpanel.SetActive(!isActive);

        imgbtn.rectTransform.anchoredPosition = isActive ? invBtnInactive : invBtnActive;

        if (!isActive)
        {
            Debug.Log("Inventory Opened");
            RefreshInventory();
        }
    }

    // --- Setup fixed number of slots only once ---
    private void InitializeSlots(int slotCount)
    {
        slotReferences.Clear();

        for (int i = 0; i < slotCount; i++)
        {
            GameObject slotGO = Instantiate(invslot, slotTarget);
            inventorySlots slot = slotGO.GetComponent<inventorySlots>();
            slotReferences.Add(slot);
        }
    }

    public void RegisterItemInModifySlot(itemHolder item)
    {
        if (!itemsInModifySlots.Contains(item))
        {
            itemsInModifySlots.Add(item);
            RefreshInventory();
        }
    }

    public void UnregisterItemInModifySlot(itemHolder item)
    {
        itemsInModifySlots.Remove(item);
    }

    private void OnDisable()
    {
        foreach (var item in itemsInModifySlots.ToList())
        {
            if (item != null)
                Destroy(item.gameObject);
        }
        itemsInModifySlots.Clear();
    }

    // --- Improved Refresh ---
    public void RefreshInventory()
    {
        bool wasActive = invpanel.activeSelf; // active to load items
        if (!wasActive)
        invpanel.SetActive(true);

        if (CancelNextRefresh) return; //Skip refresh if a swap is ongoing
        // Track used item counts from modify slots
        Dictionary<string, int> usedCounts = itemsInModifySlots
            .GroupBy(holder => holder.itemdata.getIdentifier())
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var slot in slotReferences)
        {
            itemHolder holder = slot.GetComponentInChildren<itemHolder>();
        if (holder != null)
        {
            string id = holder.itemdata.getIdentifier();
            
            // Display the quantity in inventory (ignore modify slots)
            slot.quantityValue.text = holder.itemdata.quantity.ToString();

            // Only destroy if quantity is actually 0
            if (holder.itemdata.quantity <= 0)
            {
                Destroy(holder.gameObject);
                slot.quantityValue.text = "";
            }
            else
            {
                holder.gameObject.SetActive(true);
            }
        }
        else
        {
            slot.quantityValue.text = "";
        }


        }

        // --- Handle new items that have no holder yet ---
        var existingIDs = slotReferences
            .SelectMany(s => s.GetComponentsInChildren<itemHolder>())
            .Select(h => h.itemdata.getIdentifier())
            .ToHashSet();

        var availableItems = playerInventory.itemOwned.Where(item =>
        {
            string id = item.getIdentifier();
            int used = usedCounts.TryGetValue(id, out int count) ? count : 0;
            return item.quantity > used && !existingIDs.Contains(id);
        }).ToList();

        foreach (var newItem in availableItems)
        {
            // Find an empty slot
            var emptySlot = slotReferences.FirstOrDefault(s => s.GetComponentInChildren<itemHolder>() == null);
            if (emptySlot == null) continue;

            GameObject holderGO = Instantiate(itemHolderPrefab, emptySlot.transform);
            itemHolder holder = holderGO.GetComponent<itemHolder>();
            holder.setupItem(newItem);

            string id = newItem.getIdentifier();
            int used = usedCounts.TryGetValue(id, out int count) ? count : 0;
            int remaining = newItem.quantity - used;
            emptySlot.quantityValue.text = $"{remaining}";
        }

        if (!wasActive)
        invpanel.SetActive(false); // return to previous state
    }

    public void consumeRunes()
    {
        // Create a list to track which items we're consuming and how many of each
        Dictionary<string, int> consumeCounts = new Dictionary<string, int>();
        
        // First, count how many of each item we're consuming from modify slots
        foreach (var holder in itemsInModifySlots)
        {
            if (holder == null || holder.itemdata == null) continue;
            
            string itemId = holder.itemdata.getIdentifier();
            if (consumeCounts.ContainsKey(itemId))
            {
                consumeCounts[itemId]++;
            }
            else
            {
                consumeCounts[itemId] = 1;
            }
        }
        
        // Now remove the consumed quantities from inventory
        foreach (var kvp in consumeCounts)
        {
            string itemId = kvp.Key;
            int consumeQuantity = kvp.Value;
            
            // Find the item in player inventory
            ItemInstance inventoryItem = playerInventory.itemOwned
                .Find(i => i.getIdentifier() == itemId);
                
            if (inventoryItem != null)
            {
                // Only remove the consumed quantity, not the entire item
                inventoryItem.quantity -= consumeQuantity;
                
                // If quantity becomes 0 or less, remove from inventory
                if (inventoryItem.quantity <= 0)
                {
                    playerInventory.itemOwned.Remove(inventoryItem);
                }
            }
        }
        
        // Now destroy the modify slot visuals
        foreach (var holder in itemsInModifySlots)
        {
            if (holder != null)
                Destroy(holder.gameObject);
        }
        
        itemsInModifySlots.Clear();
        RefreshInventory();
    }

public itemHolder FindHolderInInventoryByToken(string token, List<itemHolder> exclude = null)
{
    exclude = exclude ?? new List<itemHolder>();

    foreach (var slot in slotReferences)
    {
        itemHolder holder = slot.GetComponentInChildren<itemHolder>();
        if (holder == null) continue;
        if (exclude.Contains(holder)) continue;

        // Check for symbol token
        if (holder.itemdata.symbolData.HasValue)
        {
            string tok = holder.GetSymbolString(holder.itemdata.symbolData.Value);
            if (tok == token)
                return holder;
        }

        // Check for numeric token
        if (holder.itemdata.valueData.HasValue)
        {
            float holderValue = holder.itemdata.valueData.Value;
            if (float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out float tokenValue))
            {
                if (Mathf.Approximately(holderValue, tokenValue))
                    return holder;
            }
        }
    }

    return null;
}


    public Transform GetFirstEmptyInventorySlotTransform()
    {
        foreach (var slot in slotReferences)
        {
            if (slot.GetComponentInChildren<itemHolder>() == null)
                return slot.transform;
        }
        return null;
    }

    public int GetRuneCount(string token)
    {
        return PlayerInventory.GetRuneCount(token);
    }

    public void consumeRunesForTokens(List<string> tokens)
    {
        // Count how many of each rune should be removed
        Dictionary<string, int> counts = new Dictionary<string, int>();

        foreach (string token in tokens)
        {
            if (!counts.ContainsKey(token))
                counts[token] = 0;

            counts[token]++;
        }

        // Remove from PlayerInventory
        foreach (var kvp in counts)
        {
            PlayerInventory.RemoveRuneByToken(kvp.Key, kvp.Value);
        }

        // UI will rebuild after confirmModify() calls RefreshInventory()
    }


    public void ForceFullRebuild()
    {
        // Destroy all item holders in UI
        foreach (var slot in slotReferences)
        {
            var holder = slot.GetComponentInChildren<itemHolder>();
            if (holder != null)
                Destroy(holder.gameObject);

            slot.quantityValue.text = "";
        }

        itemsInModifySlots.Clear();

        RefreshInventory();
    }

    public void EnsureSlotsInitialized(int slotCount = 22)
    {
        if (slotReferences == null || slotReferences.Count == 0)
            InitializeSlots(slotCount);
    }


}
