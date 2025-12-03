using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class AutoScrollDesc : MonoBehaviour, IBeginDragHandler, IEndDragHandler
{
    [SerializeField] ScrollRect autoScrollRect;
    [SerializeField] bool ableToScroll = true;
    [SerializeField] float autoScrollSpeed = 1f;
    [SerializeField] float setTimeToAutoScroll = 3;
    private float timeToAutoScroll;
    [SerializeField] float setTimeToReturnToStart = 3;
    private float timeToReturnToStart;

    void Start()
    {
        if (autoScrollRect == null) autoScrollRect = GetComponent<ScrollRect>();
        timeToAutoScroll = setTimeToAutoScroll;
        timeToReturnToStart = setTimeToReturnToStart;
    }

    void Update()
    {
        AutoScrollpdate();
    }

void AutoScrollpdate()
{
    if (ableToScroll)
    {
        if (ReachedEnd()) 
        {
            if (timeToReturnToStart > 0)
            {
                timeToReturnToStart -= Time.deltaTime;
            }
            else
            {
                autoScrollRect.verticalScrollbar.value = 1; // reset to top
                timeToReturnToStart = setTimeToReturnToStart;

                // Reset the auto scroll timer here to wait before scrolling down again
                timeToAutoScroll = setTimeToAutoScroll;
            }
        }
        else if (autoScrollRect.verticalScrollbar.value >= 1f) 
        {
            // Wait at top before scrolling down
            if (timeToAutoScroll > 0)
            {
                timeToAutoScroll -= Time.deltaTime;
            }
            else
            {
                autoScrollRect.verticalScrollbar.value -= autoScrollSpeed * Time.deltaTime;
            }
        }
        else // scrolling in between top and bottom
        {
            // Just scroll down normally
            autoScrollRect.verticalScrollbar.value -= autoScrollSpeed * Time.deltaTime;
        }
    }
    else
    {
        timeToAutoScroll = setTimeToAutoScroll;
    }
}


    bool ReachedEnd()
    {
        return autoScrollRect.verticalScrollbar.value <= 0;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        ableToScroll = false;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        ableToScroll = true;
    }
}
