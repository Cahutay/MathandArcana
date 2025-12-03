using UnityEngine;

public class PlayerResources : MonoBehaviour
{
    [Header("Resource References")]
    public Healthscript healthScript;
    public ManaScript manaScript;
    public ExperienceScript experienceScript;

    void Awake()
    {
        if (healthScript == null)
            healthScript = GetComponent<Healthscript>();

        if (manaScript == null)
            manaScript = GetComponent<ManaScript>();

        if (experienceScript == null)
            experienceScript = GetComponent<ExperienceScript>();

        if (healthScript != null && !healthScript.gameObject.activeSelf)
            healthScript.gameObject.SetActive(true);

        if (manaScript != null && !manaScript.gameObject.activeSelf)
            manaScript.gameObject.SetActive(true);

        if (experienceScript != null && !experienceScript.gameObject.activeSelf)
            experienceScript.gameObject.SetActive(true);
    }

    void Start()
    {
        healthScript?.Heal(0);
        manaScript?.RestoreMana(0);
        experienceScript?.AddExperience(0);
    }

    // Called once when the player's turn starts
    public void RegenerateTurnResources()
    {
        manaScript?.RegenerateManaPerTurn();
        // Optionally add HP regen per turn later
    }

    // Health Management
    public void DamagePlayer(int amount) => healthScript?.TakeDamage(amount);
    public void HealPlayer(int amount) => healthScript?.Heal(amount);
    public int GetCurrentHealth() => healthScript != null ? healthScript.currentHealth : 0;
    public int GetMaxHealth() => healthScript != null ? healthScript.maxHealth : 0;

    // Mana Management
    public bool TryUseMana(int amount) => manaScript != null && manaScript.UseMana(amount);
    public void RestoreMana(int amount) => manaScript?.RestoreMana(amount);
    public bool HasEnoughMana(int amount) => manaScript != null && manaScript.HasMana(amount);
    public int GetCurrentMana() => manaScript != null ? manaScript.currentMana : 0;
    public int GetMaxMana() => manaScript != null ? manaScript.maxMana : 0;

    // Experience Management
    public void AddXP(int amount)
    {
        experienceScript?.AddExperience(amount);
    }

    public int GetCurrentXP() => experienceScript != null ? experienceScript.CurrentXP : 0;
    public int GetCurrentLevel() => experienceScript != null ? experienceScript.CurrentLevel : 1;
    public int GetXPToNextLevel() => experienceScript != null ? experienceScript.XPToNextLevel : 100;
}
