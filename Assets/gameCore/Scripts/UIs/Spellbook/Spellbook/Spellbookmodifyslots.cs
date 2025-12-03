using UnityEngine;
using UnityEngine.EventSystems;

public class Spellbookmodifyslots : MonoBehaviour, IDropHandler
{
    private ItemInstance itemData;
    [SerializeField] private bool isLocked = true;
    public bool IsLocked => isLocked;

    public void OnDrop(PointerEventData eventData)
    {
        if (IsLocked) return;
        if (eventData.pointerDrag == null) return;
        if (transform.childCount > 2) return;

        GameObject droppedItem = eventData.pointerDrag;
        itemHolder holder = droppedItem.GetComponent<itemHolder>();
        if (holder == null) return;
        itemData = holder.itemdata;
        droppedItem.transform.SetParent(transform);
        droppedItem.transform.localPosition = Vector3.zero;
        holder.parentAftDrag = transform;

        inventoryTab.Instance.RegisterItemInModifySlot(holder);
    }
    public void unlockSlot()
    {
        isLocked = false;
    }
    public void visualUpdate()
    {
        foreach (Transform child in this.transform)
        {
            if (child.name == "locked")
            {
                child.gameObject.SetActive(true);
                break;
            }
        }

    }


    private void OnDestroy()
    {
        var holder = GetComponentInChildren<itemHolder>();
        if (holder != null)
        {
            inventoryTab.Instance?.UnregisterItemInModifySlot(holder);
        }
    }
}
