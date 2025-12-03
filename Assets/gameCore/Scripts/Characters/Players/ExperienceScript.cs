using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class ExperienceScript : MonoBehaviour
{
    [Header("Experience Settings")]
    [SerializeField] public int currentLevel = 1;
    [SerializeField] public int currentXP = 0;
    [SerializeField] public int xpToNextLevel = 100;
    [SerializeField] private float xpGrowthRate = 1.25f;

    [Header("UI References")]
    [SerializeField] private Slider xpBar;
    [SerializeField] private TextMeshProUGUI levelText;

    // Level up subscription
    public UnityEvent<int> OnLevelUpEvent = new UnityEvent<int>();

    void Start()
    {
        UpdateXPUI();
    }

    public void AddExperience(int amount)
    {
        currentXP += amount;
        Debug.Log($"Gained {amount} XP! ({currentXP}/{xpToNextLevel})");

        while (currentXP >= xpToNextLevel)
        {
            currentXP -= xpToNextLevel;
            LevelUp();
        }

        UpdateXPUI();
    }

    private void LevelUp()
    {
        currentLevel++;
        xpToNextLevel = Mathf.RoundToInt(xpToNextLevel * xpGrowthRate);
        Debug.Log($"Level Up! Now Level {currentLevel}");

        OnLevelUpEvent?.Invoke(currentLevel); // Notify listeners
        UpdateXPUI();
    }

    private void UpdateXPUI()
    {
        if (xpBar != null)
            xpBar.value = (float)currentXP / xpToNextLevel;

        if (levelText != null)
            levelText.text = $"{currentLevel}";
    }
    public int CurrentXP => currentXP;
    public int CurrentLevel => currentLevel;
    public int XPToNextLevel { get => xpToNextLevel; set => xpToNextLevel = value; }

}
