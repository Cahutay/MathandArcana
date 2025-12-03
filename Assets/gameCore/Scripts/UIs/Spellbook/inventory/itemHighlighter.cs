using UnityEngine;
using UnityEngine.EventSystems;

public class SlotHighlighter : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] GameObject highlight;
     
    public void OnPointerEnter(PointerEventData eventData)
    {
        if(itemHolder.isdragging)
            highlight.SetActive(true);

        Debug.Log("Pointer entered slot");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        highlight.SetActive(false);
    }
}