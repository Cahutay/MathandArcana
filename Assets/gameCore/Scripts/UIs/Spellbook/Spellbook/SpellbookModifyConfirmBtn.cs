using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SpellbookModifySpellbookModifyConfirmBtn : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Sprite pressed;
    public Sprite unpressed;
    private Image buttonImage;

    void Start()
    { 
        buttonImage = GetComponent<Image>();
        buttonImage.sprite = unpressed;

    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        buttonImage.sprite = pressed;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        buttonImage.sprite=unpressed;
    }
}
