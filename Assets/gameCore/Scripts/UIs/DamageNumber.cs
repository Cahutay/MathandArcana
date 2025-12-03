using UnityEngine;
using TMPro;
using System.Collections;

public class DamageNumber : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private float fontSize = 24f;
    [SerializeField] private float floatSpeed = 1f;
    [SerializeField] private float floatDistance = 1f;
    [SerializeField] private float fadeSpeed = 1f;
    [SerializeField] private float flashDuration = 0.1f;
    [SerializeField] private Color damageColor = Color.red;
    [SerializeField] private Color flashColor = Color.white;
    
    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private Vector3 startPosition;
    
    private void Awake()
    {
       
        canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
        }
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 9999; 
        

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
       
        if (damageText == null)
        {
            damageText = GetComponentInChildren<TextMeshProUGUI>();
            if (damageText == null)
            {
                GameObject textObj = new GameObject("DamageText");
                textObj.transform.SetParent(transform);
                textObj.transform.localPosition = Vector3.zero;
                damageText = textObj.AddComponent<TextMeshProUGUI>();
                damageText.fontSize = fontSize;
                damageText.alignment = TextAlignmentOptions.Center;
            }
        }
        
       
        transform.localScale = Vector3.one * 0.01f;
    }
    
    public void Initialize(float damage, Vector3 worldPosition)
    {
        
        transform.position = worldPosition;
        startPosition = worldPosition;
        
       
        damageText.text = Mathf.RoundToInt(damage).ToString();
        damageText.fontSize = fontSize;
        damageText.color = damageColor;
        
        StartCoroutine(AnimateDamage());
    }
    
    private IEnumerator AnimateDamage()
    {
        
        damageText.color = flashColor;
        yield return new WaitForSeconds(flashDuration);
        damageText.color = damageColor;
        float elapsed = 0f;
        float duration = floatDistance / floatSpeed;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            
            transform.position = startPosition + Vector3.up * (floatDistance * progress);
            canvasGroup.alpha = 1f - (progress * fadeSpeed);
            
            yield return null;
        }
        Destroy(gameObject);
    }
}