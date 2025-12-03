using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class inventorySlots : MonoBehaviour, IDropHandler
{
    [SerializeField] public TextMeshProUGUI quantityValue;

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;
        if (transform.childCount > 2) return;

        GameObject droppedItem = eventData.pointerDrag;
        itemHolder holder = droppedItem.GetComponent<itemHolder>();
        if (holder == null) return;

        //Prevent refresh from breaking the swap visuals
        inventoryTab.Instance.CancelNextRefresh = true;

        // --- Perform the visual + logical placement ---
        quantityValue.text = holder.itemdata.quantity.ToString();
        droppedItem.transform.SetParent(transform);
        droppedItem.transform.localPosition = Vector3.zero;
        holder.parentAftDrag = transform;

        //Handle modify slot unlink safely
        inventoryTab.Instance.UnregisterItemInModifySlot(holder);

        //Allow refresh again and trigger it AFTER the swap is stable
        inventoryTab.Instance.CancelNextRefresh = false;
        inventoryTab.Instance.RefreshInventory();
    }
}
