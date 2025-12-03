using UnityEngine;
using System.Collections; 
public class UiTweening : MonoBehaviour
{
    [Header("Tween Settings")]
    [SerializeField] private RectTransform menuTransform;
    [SerializeField] private float popupDuration = 0.3f;
    [SerializeField] private AnimationCurve popupCurve = null;

    private Coroutine popupCoroutine;

    // Call this from your button's OnClick event
    private void OnEnable()
    {
        menuTransform.localScale = Vector3.zero;
    }

    public void ShowMenuPopup()
    {
        if (popupCoroutine != null)
            StopCoroutine(popupCoroutine);
        popupCoroutine = StartCoroutine(PopupAnimation());
       
    }

    private IEnumerator PopupAnimation()
    {
        menuTransform.localScale = Vector3.zero;
        float elapsed = 0f;
        while (elapsed < popupDuration)
        {
            float t = elapsed / popupDuration;
            float scale = popupCurve != null ? popupCurve.Evaluate(t) : t;
            menuTransform.localScale = Vector3.one * scale;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        menuTransform.localScale = Vector3.one;
    }
}