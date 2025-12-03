using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class Spellbookicon_animcontrol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Button spellButton;
    private Animator animator;

    private void Start()
    {
        spellButton.onClick.AddListener(OnButtonClicked);
        animator = GetComponent<Animator>();
    }

    private void OnButtonClicked()
    {
        Debug.Log("click");
        animator.SetTrigger("click");
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log("Mouse is hover");
        animator.SetTrigger("hover");
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Debug.Log("Mouse left");
        animator.SetTrigger("dishover");
    }
}
