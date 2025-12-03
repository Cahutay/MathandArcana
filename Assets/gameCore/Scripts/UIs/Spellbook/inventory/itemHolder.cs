using TMPro;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
public class itemHolder : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    
    public Transform parentAftDrag;
    public ItemInstance itemdata;
    public Image img;
    [SerializeField] TextMeshProUGUI visualValue;
    public static bool isdragging;
    private CanvasGroup canvasGroup;
    public bool isSlotted;
    private Vector3 startPosition; // Save position bago mag drag
    private string charHold;
    
    public void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }
    public void OnBeginDrag(PointerEventData eventData)
    {
      
        parentAftDrag = transform.parent;
        startPosition = transform.position; // store original position

        var slot = parentAftDrag.GetComponent<inventorySlots>();
        if (slot != null) slot.quantityValue.text = ""; // Clear old quantity number
        
       transform.SetParent(transform.root);
       transform.SetAsLastSibling();
        img.raycastTarget = false;
        if (canvasGroup != null) canvasGroup.blocksRaycasts = false;
        isdragging = true;
         

    }
    public void OnDrag(PointerEventData eventData)
    {
       
        transform.position = Input.mousePosition;
    }
public void OnEndDrag(PointerEventData eventData)
{
    Transform droptarget = eventData.pointerEnter?.transform;

    //Find the real target container (ignore text/images)
    Transform validTarget = FindValidDropTarget(droptarget);

    if (validTarget != null)
    {
        //Case 1: Swapping with another item
        itemHolder targetHolder = validTarget.GetComponentInChildren<itemHolder>();
        if (targetHolder != null && targetHolder != this)
        {
            StartCoroutine(SwapItemsSafely(targetHolder));
            return;
        }

        //Case 2: Dropping into a valid modify slot
        Spellbookmodifyslots modifySlot = validTarget.GetComponent<Spellbookmodifyslots>();
        if (modifySlot != null && !modifySlot.IsLocked)
        {
            transform.SetParent(modifySlot.transform);
            transform.localPosition = Vector3.zero;
            isSlotted = true;

            inventoryTab.Instance.RegisterItemInModifySlot(this);
            inventoryTab.Instance.RefreshInventory();
            RestoreInteraction();
            return;
        }

//Case 3: Dropping into an inventory slot (COMPLETE MERGE LOGIC)
inventorySlots invSlot = validTarget.GetComponent<inventorySlots>();
if (invSlot != null)
{
    // Check if target slot is empty
    itemHolder existingHolder = invSlot.GetComponentInChildren<itemHolder>();
    
    if (existingHolder != null && existingHolder != this)
    {
        // Handle non-empty slot - MERGE if same item type
        if (existingHolder.itemdata.getIdentifier() == itemdata.getIdentifier())
        {
            Debug.Log("Merging with item in target slot");
            
            // MERGE: Add quantities and destroy the dragged item
            int originalQuantity = existingHolder.itemdata.quantity;
            int newQuantity = originalQuantity; // Only add 1
            
            // Find the actual item in PlayerInventory and update its quantity
            ItemInstance inventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
                .Find(i => i.getIdentifier() == existingHolder.itemdata.getIdentifier());
            
            if (inventoryItem != null)
            {
                // Update the quantity in the actual inventory data
                inventoryItem.quantity = newQuantity;
                
                // Also update the target holder's itemdata to match
                existingHolder.itemdata.quantity = newQuantity;
            }
            
            // Remove the dragged item from inventory (since it's merged)
            ItemInstance draggedInventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
                .Find(i => i.getIdentifier() == itemdata.getIdentifier() && i != inventoryItem);
            
            if (draggedInventoryItem != null)
            {
                inventoryTab.Instance.PlayerInventory.itemOwned.Remove(draggedInventoryItem);
            }
            
            // Unregister from modify slot if this came from one
            inventoryTab.Instance.UnregisterItemInModifySlot(this);
            
            // Update slot quantity display
            invSlot.quantityValue.text = newQuantity.ToString();
            
            // Destroy the dragged item (this one)
            Destroy(gameObject);
            
            RestoreInteraction();
            return;
        }
        else
        {
            // Different items - Check if identical item exists elsewhere in inventory
            itemHolder existingVisualForSameItem = FindExistingVisualForSameItem();
            
            if (existingVisualForSameItem != null && existingVisualForSameItem != this)
            {
                Debug.Log("Found existing identical item elsewhere, merging before swap");
                
                // MERGE: Add quantities to the existing identical item - only add 1
                existingVisualForSameItem.itemdata.quantity += 0;
                
                // Update the actual inventory data
                ItemInstance inventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
                    .Find(i => i.getIdentifier() == existingVisualForSameItem.itemdata.getIdentifier());
                
                if (inventoryItem != null)
                {
                    inventoryItem.quantity = existingVisualForSameItem.itemdata.quantity;
                }
                
                // Update the slot quantity display of the existing visual's slot
                var existingSlot = existingVisualForSameItem.transform.parent.GetComponent<inventorySlots>();
                if (existingSlot != null)
                {
                    existingSlot.quantityValue.text = existingVisualForSameItem.itemdata.quantity.ToString();
                }
                
                // Remove the dragged item from inventory
                ItemInstance draggedInventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
                    .Find(i => i.getIdentifier() == itemdata.getIdentifier() && i != inventoryItem);
                
                if (draggedInventoryItem != null)
                {
                    inventoryTab.Instance.PlayerInventory.itemOwned.Remove(draggedInventoryItem);
                }
                
                // Unregister from modify slot if needed
                inventoryTab.Instance.UnregisterItemInModifySlot(this);
                
                // Now swap the target slot's item with nothing (since our dragged item is destroyed)
                // This effectively moves the target slot's item to our original position
                existingHolder.transform.SetParent(parentAftDrag);
                existingHolder.transform.localPosition = Vector3.zero;
                
                // Update the original slot's quantity display
                var originalSlot = parentAftDrag.GetComponent<inventorySlots>();
                if (originalSlot != null)
                {
                    originalSlot.quantityValue.text = existingHolder.itemdata.quantity.ToString();
                }
                
                // Clear the target slot's quantity (it's now empty)
                invSlot.quantityValue.text = "";
                
                // Destroy the dragged item
                Destroy(gameObject);
                
                RestoreInteraction();
                return;
            }
            else
            {
                // No identical item found - do normal swap
                StartCoroutine(SwapItemsSafely(existingHolder));
                return;
            }
        }
    }
    else
    {
        // TARGET SLOT IS EMPTY - Check if this SAME item already has a visual in another inventory slot
        itemHolder existingVisualForSameItem = FindExistingVisualForSameItem();
        
        if (existingVisualForSameItem != null && existingVisualForSameItem != this)
        {
            Debug.Log("Found existing visual for same item, merging quantities");
            
            // UPDATE THE ACTUAL INVENTORY DATA FIRST
            ItemInstance inventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
                .Find(i => i.getIdentifier() == itemdata.getIdentifier());
            
            if (inventoryItem != null)
            {
                // Update the actual inventory data - only add 1
                inventoryItem.quantity += 0;
                
                // Then update the visual holder to match
                existingVisualForSameItem.itemdata.quantity = inventoryItem.quantity;
            }
            
            // Update the slot quantity display of the existing visual's slot
            var existingSlot = existingVisualForSameItem.transform.parent.GetComponent<inventorySlots>();
            if (existingSlot != null)
            {
                existingSlot.quantityValue.text = existingVisualForSameItem.itemdata.quantity.ToString();
                Debug.Log($"Updated existing slot quantity to: {existingVisualForSameItem.itemdata.quantity}");
            }
            
            // Clear the quantity text of the empty slot we were dropping on
            invSlot.quantityValue.text = "";
            
            // Unregister from modify slot
            inventoryTab.Instance.UnregisterItemInModifySlot(this);
            
            // Destroy the dragged item visual (we're merging into the existing one)
            Destroy(gameObject);
            
            RestoreInteraction();
            return;
        }
        
        // If no existing visual found, just move to empty slot
        Debug.Log("No existing visual found, moving to empty slot");
        transform.SetParent(invSlot.transform);
        transform.localPosition = Vector3.zero;
        
        // Update quantity display
        var itemInInventory = inventoryTab.Instance.PlayerInventory.itemOwned
            .Find(i => i.getIdentifier() == itemdata.getIdentifier());
        if (itemInInventory != null)
            invSlot.quantityValue.text = itemInInventory.quantity.ToString();
        
        // Unregister if it came from modify slot
        inventoryTab.Instance.UnregisterItemInModifySlot(this);
        
        isSlotted = false;
    }
    
    // Refresh inventory
    inventoryTab.Instance.RefreshInventory();
    RestoreInteraction();
    return;
}
    }

    //If dropped outside any valid slot, snap back
    transform.SetParent(parentAftDrag);
    transform.position = startPosition;

    var slot = parentAftDrag.GetComponent<inventorySlots>();
    if (slot != null)
    {
        slot.quantityValue.text = inventoryTab.Instance.PlayerInventory
            .itemOwned
            .Find(i => i.getIdentifier() == itemdata.getIdentifier())?.quantity.ToString();
    }

    RestoreInteraction();
}

    // Helper method to find the itemHolder for a specific ItemInstance
    private itemHolder FindItemHolderForItem(ItemInstance item)
    {
        if (item == null) return null;

        // Search through all inventory slots
        foreach (var slot in inventoryTab.Instance.slotReferences)
        {
            if (slot == null) continue;

            itemHolder holder = slot.GetComponentInChildren<itemHolder>();
            if (holder != null && holder.itemdata != null && holder.itemdata == item)
            {
                return holder;
            }
        }
        return null;
    }
    
    // Helper method to find if there's already a visual representation of this same item in inventory slots
private itemHolder FindExistingVisualForSameItem()
{
    // Get the identifier of this item
    string currentId = itemdata.getIdentifier();
    
    // Search through all inventory slots
    foreach (var slot in inventoryTab.Instance.slotReferences)
    {
        if (slot == null) continue;
        
        itemHolder holder = slot.GetComponentInChildren<itemHolder>();
        // Check if we found a holder that:
        // 1. Exists
        // 2. Is not this current dragged item
        // 3. Has the same item identifier
        // 4. Is in an inventory slot (not a modify slot)
        if (holder != null && 
            holder != this && 
            holder.itemdata.getIdentifier() == currentId &&
            holder.transform.parent.GetComponent<inventorySlots>() != null)
        {
            return holder;
        }
    }
    return null;
}

//Swap routine with merge capability
private IEnumerator SwapItemsSafely(itemHolder targetHolder)
{
    //Prevent premature refresh while swapping
    inventoryTab.Instance.CancelNextRefresh = true;

    yield return null; //Let UI settle for one frame

    // Check if we're swapping with the same item type (should merge instead of swap)
    if (targetHolder.itemdata.getIdentifier() == itemdata.getIdentifier())
    {
        // MERGE: Add quantities and destroy the dragged item
        int originalQuantity = targetHolder.itemdata.quantity;
        int newQuantity = originalQuantity + 0; // Only add 1
        
        // Find the actual item in PlayerInventory and update its quantity
        ItemInstance inventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
            .Find(i => i.getIdentifier() == targetHolder.itemdata.getIdentifier());
        
        if (inventoryItem != null)
        {
            // Update the quantity in the actual inventory data
            inventoryItem.quantity = newQuantity;
            
            // Also update the target holder's itemdata to match
            targetHolder.itemdata.quantity = newQuantity;
        }
        
        // Remove the dragged item from inventory (since it's merged)
        ItemInstance draggedInventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
            .Find(i => i.getIdentifier() == itemdata.getIdentifier() && i != inventoryItem);
        
        if (draggedInventoryItem != null)
        {
            inventoryTab.Instance.PlayerInventory.itemOwned.Remove(draggedInventoryItem);
        }
        
        // Unregister from modify slot if this came from one
        inventoryTab.Instance.UnregisterItemInModifySlot(this);
        
        // Update slot quantity display
        var targetSlot = targetHolder.transform.parent.GetComponent<inventorySlots>();
        if (targetSlot != null)
            targetSlot.quantityValue.text = newQuantity.ToString();
        
        // Destroy the dragged item (this one)
        Destroy(gameObject);
    }
    else
    {
        Transform mySlot = parentAftDrag;
        Transform targetSlot = targetHolder.transform.parent;

        if (mySlot == null || targetSlot == null) yield break;

        bool myWasModifySlot = mySlot.GetComponent<Spellbookmodifyslots>() != null;
        bool targetWasModifySlot = targetSlot.GetComponent<Spellbookmodifyslots>() != null;

        // Check if the item going to inventory should merge with existing items
        itemHolder itemGoingToInventory = null;
        Transform inventorySlotForMerge = null;
        
        if (myWasModifySlot && !targetWasModifySlot)
        {
            // This item (from modify slot) is going to an inventory slot
            itemGoingToInventory = this;
            inventorySlotForMerge = targetSlot;
        }
        else if (!myWasModifySlot && targetWasModifySlot)
        {
            // Target item (from modify slot) is going to an inventory slot
            itemGoingToInventory = targetHolder;
            inventorySlotForMerge = mySlot;
        }
        
        // If an item is going from modify slot to inventory, check for merge
        if (itemGoingToInventory != null)
        {
            itemHolder existingVisualForSameItem = itemGoingToInventory.FindExistingVisualForSameItem();
            
            if (existingVisualForSameItem != null && existingVisualForSameItem != itemGoingToInventory)
            {
                Debug.Log("Item from modify slot should merge with existing inventory item during swap");
                
                // MERGE: Add quantities to the existing identical item - only add 1
                existingVisualForSameItem.itemdata.quantity += 0;
                
                // Update the actual inventory data
                ItemInstance inventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
                    .Find(i => i.getIdentifier() == existingVisualForSameItem.itemdata.getIdentifier());
                
                if (inventoryItem != null)
                {
                    inventoryItem.quantity = existingVisualForSameItem.itemdata.quantity;
                }
                
                // Update the slot quantity display of the existing visual's slot
                var existingSlot = existingVisualForSameItem.transform.parent.GetComponent<inventorySlots>();
                if (existingSlot != null)
                {
                    existingSlot.quantityValue.text = existingVisualForSameItem.itemdata.quantity.ToString();
                }
                
                // Remove the item going to inventory from inventory (since it's merged)
                ItemInstance mergedInventoryItem = inventoryTab.Instance.PlayerInventory.itemOwned
                    .Find(i => i.getIdentifier() == itemGoingToInventory.itemdata.getIdentifier() && i != inventoryItem);
                
                if (mergedInventoryItem != null)
                {
                    inventoryTab.Instance.PlayerInventory.itemOwned.Remove(mergedInventoryItem);
                }
                
                // Clear the slot where the item would have gone
                var mergeSlot = inventorySlotForMerge.GetComponent<inventorySlots>();
                if (mergeSlot != null)
                {
                    mergeSlot.quantityValue.text = "";
                }
                
                // Now perform the swap but without the merged item
                if (myWasModifySlot && !targetWasModifySlot)
                {
                    // This item is being merged, so just move target item to modify slot
                    targetHolder.transform.SetParent(mySlot);
                    targetHolder.transform.localPosition = Vector3.zero;
                    
                    // Update registration
                    inventoryTab.Instance.UnregisterItemInModifySlot(this);
                    inventoryTab.Instance.RegisterItemInModifySlot(targetHolder);
                    
                    // Destroy the merged item (this one)
                    Destroy(gameObject);
                }
                else if (!myWasModifySlot && targetWasModifySlot)
                {
                    // Target item is being merged, so just move this item to modify slot
                    transform.SetParent(targetSlot);
                    transform.localPosition = Vector3.zero;
                    
                    // Update registration
                    inventoryTab.Instance.UnregisterItemInModifySlot(targetHolder);
                    inventoryTab.Instance.RegisterItemInModifySlot(this);
                    
                    // Destroy the merged item (targetHolder)
                    Destroy(targetHolder.gameObject);
                }
                
                // Restore interaction
                img.raycastTarget = true;
                if (targetHolder != null && targetHolder != itemGoingToInventory) 
                    targetHolder.img.raycastTarget = true;

                if (canvasGroup != null) canvasGroup.blocksRaycasts = true;
                isdragging = false;

                // Refresh and return
                inventoryTab.Instance.CancelNextRefresh = false;
                inventoryTab.Instance.RefreshInventory();
                yield break;
            }
        }
        
        // ORIGINAL SWAP LOGIC for different items (no merge needed)
        //Swap their parents visually
        targetHolder.transform.SetParent(mySlot);
        targetHolder.transform.localPosition = Vector3.zero;

        transform.SetParent(targetSlot);
        transform.localPosition = Vector3.zero;

        //Update registration safely
        if (myWasModifySlot && !targetWasModifySlot)
        {
            inventoryTab.Instance.UnregisterItemInModifySlot(this);
            inventoryTab.Instance.RegisterItemInModifySlot(targetHolder);
        }
        else if (!myWasModifySlot && targetWasModifySlot)
        {
            inventoryTab.Instance.RegisterItemInModifySlot(this);
            inventoryTab.Instance.UnregisterItemInModifySlot(targetHolder);
        }

        //Force quantity labels to update without destroying holders
        inventorySlots myInv = mySlot.GetComponent<inventorySlots>();
        inventorySlots targetInv = targetSlot.GetComponent<inventorySlots>();

        if (myInv != null)
            myInv.quantityValue.text = targetHolder.itemdata.quantity.ToString();

        if (targetInv != null)
            targetInv.quantityValue.text = itemdata.quantity.ToString();
    }

    //Restore interaction
    img.raycastTarget = true;
    if (targetHolder != null) targetHolder.img.raycastTarget = true;

    if (canvasGroup != null) canvasGroup.blocksRaycasts = true;
    isdragging = false;

    //Now refresh after safe swap/merge
    inventoryTab.Instance.CancelNextRefresh = false;
    inventoryTab.Instance.RefreshInventory();
}


//Walk up the hierarchy until we find a valid drop container
private Transform FindValidDropTarget(Transform current)
{
    while (current != null)
    {
        if (current.GetComponent<inventorySlots>() != null ||
            current.GetComponent<Spellbookmodifyslots>() != null)
            return current;
        current = current.parent;
    }
    return null;
}

//Small helper to cleanly re-enable interaction
private void RestoreInteraction()
{
    img.raycastTarget = true;
    if (canvasGroup != null) canvasGroup.blocksRaycasts = true;
    isdragging = false;
}
    public void setupItem(ItemInstance newItem)
    {
        if (newItem == null)
        {
            img.sprite = null;
            img.color = new Color(0, 0, 0, 0);
            itemdata = null;
            return;
        }
        else
        {
            itemdata = newItem;
            img.sprite = newItem.item.baseSprite;
            visualValue = GetComponentInChildren<TextMeshProUGUI>();
            if (itemdata.valueData.HasValue)
                visualValue.text = itemdata.valueData.ToString();
            else if (itemdata.symbolData.HasValue)
            {
                charHold = GetSymbolString(itemdata.symbolData.Value);
                if (charHold == "*")
                {
                    visualValue.text = "x";
                }
                else if (charHold == "/")
                {
                    visualValue.text = "÷";
                }
                else
                {
                    visualValue.text = charHold;
                }
            }
        }
    }
    public string GetSymbolString(operatorType op)
    {
        return op switch
        {
            operatorType.add => "+",
            operatorType.subtract => "-",  // Changed from "−" to "-" for token matching
            operatorType.multiply => "*",
            operatorType.divide => "/",
            _ => "?"
        };
    }

}