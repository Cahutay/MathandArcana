using UnityEngine; 
using UnityEngine.UI;
public class Healthscript : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] public int maxHealth = 100;
    [SerializeField] public int currentHealth;
    
    [Header("UI References")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private Text healthText;
    
    [Header("Visual Feedback")]
    [SerializeField] private Color normalColor = Color.green;
    [SerializeField] private Color lowHealthColor = Color.red;
    [SerializeField] private GameObject damageEffectPrefab;
    [SerializeField] private GameObject healEffectPrefab;
    
    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
    }
    
    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        
        // Show damage effect
        if (damageEffectPrefab != null)
        {
            Instantiate(damageEffectPrefab, transform.position, Quaternion.identity);
        }
        
        // Update UI
        UpdateHealthUI();
        
        // Check for death
        if (currentHealth <= 0)
        {
            OnDeath();
        }
        
        Debug.Log($"{gameObject.name} took {damage} damage. Health: {currentHealth}/{maxHealth}");
    }
    
    public void Heal(int healAmount)
    {
        int oldHealth = currentHealth;
        currentHealth += healAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        
        int actualHealing = currentHealth - oldHealth;
        
        // Show heal effect
        if (healEffectPrefab != null && actualHealing > 0)
        {
            Instantiate(healEffectPrefab, transform.position, Quaternion.identity);
        }
        
        // Update UI
        UpdateHealthUI();
        
        Debug.Log($"{gameObject.name} healed for {actualHealing}. Health: {currentHealth}/{maxHealth}");
    }
    
    void UpdateHealthUI()
    {
        // Update health bar
        if (healthBar != null)
        {
            healthBar.value = (float)currentHealth / maxHealth;
            
            // Change color based on health percentage
            float healthPercentage = (float)currentHealth / maxHealth;
            Image fillImage = healthBar.fillRect.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.color = Color.Lerp(lowHealthColor, normalColor, healthPercentage);
            }
        }
        
        // Update health text
        if (healthText != null)
        {
            healthText.text = $"{currentHealth}/{maxHealth}";
        }
    }
    
    void OnDeath()
    {
        Debug.Log($"{gameObject.name} died!");
        
        // Add death effects here
        // For example: play death animation, drop items, etc.
        
        // Disable or destroy the object
        gameObject.SetActive(false);
    }
    
    // Public getters
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsAlive => currentHealth > 0;
    public float HealthPercentage => (float)currentHealth / maxHealth;
}
