using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LvlUPspellreward : MonoBehaviour
{
    private PlayerSpellController playerSpellController;
    [SerializeField] private SpellSelectionUI spellSelectionUI;
    [SerializeField] private int unlockEveryXLevels = 5; // unlock every 5 levels

    private int pendingRewards = 0;
    private bool awaitingSelection = false;

    void Start()
    {
        playerSpellController = FindAnyObjectByType<PlayerSpellController>();

        if (playerSpellController == null)
            Debug.LogError("[LvlUPspellreward] PlayerSpellController not found!");

        var xpScript = FindAnyObjectByType<ExperienceScript>();
        if (xpScript != null)
        {
            xpScript.OnLevelUpEvent.AddListener(OnPlayerLevelUp);
        }
        else
        {
            Debug.LogWarning("[LvlUPspellreward] ExperienceScript not found.");
        }
    }

    private void OnPlayerLevelUp(int newLevel)
    {
        if (newLevel % unlockEveryXLevels != 0) return;

        // Increment pending rewards and attempt to show next if nothing active
        pendingRewards++;
        Debug.Log($"[LvlUP] Queued level-up reward. pendingRewards = {pendingRewards}");

        if (!awaitingSelection && (spellSelectionUI == null || !spellSelectionUI.gameObject.activeSelf))
        {
            ShowNextReward();
        }
    }

    // Shows next pending reward (if any)
    private void ShowNextReward()
    {
        if (pendingRewards <= 0) return;

        // Determine which tier to offer from current learned state
        SpellTier nextTier = DetermineNextTier();

        // Compute available spells at display time
        List<Spell> availableSpells = GetAvailableSpells(nextTier);

        Debug.Log($"[LvlUP] Showing reward for tier {nextTier}. available = {availableSpells.Count}");

        // If nothing available for this tier, skip this reward and try next queued one
        if (availableSpells.Count == 0)
        {
            Debug.Log($"No more {nextTier} spells to unlock. Skipping one pending reward.");
            pendingRewards--;
            // Try again (in case next tier has spells)
            if (pendingRewards > 0) ShowNextReward();
            return;
        }

        // Choose up to 3 random options
        List<Spell> choices = availableSpells.OrderBy(s => Random.value).Take(3).ToList();

        // Mark that we are waiting for player selection
        awaitingSelection = true;

        // Show popup
        spellSelectionUI.ShowSpellChoices(choices, (Spell chosen) =>
        {
            // Called when player chooses a spell
            if (chosen != null)
            {
                bool added = playerSpellController.LearnNewSpell(chosen);
                if (added)
                {
                    Debug.Log($"[LvlUP] Learned spell: {chosen.spellName}");
                    // SpellbookUI refreshed inside LearnNewSpell already, but ok to call again:
                    SpellbookUI.Instance?.RefreshPage();
                }
                else
                {
                    Debug.Log($"[LvlUP] Could not add {chosen.spellName} (maybe already known).");
                }
            }

            // selection done -> decrement pending & continue
            awaitingSelection = false;
            pendingRewards--;
            ShowNextReward();
        });
    }

    // Called when popup Hide() is invoked (skip or closed)
    private void OnPopupClosed()
    {
        // If the popup closed while we were still awaiting a selection, we treat that as consumed (skip)
        if (awaitingSelection)
        {
            awaitingSelection = false;
            pendingRewards--;
            Debug.Log("[LvlUP] Popup closed without choosing. Continuing to next reward if any.");
            ShowNextReward();
        }
    }

    private SpellTier DetermineNextTier()
    {
        // If player hasn't learned all Basic -> Basic
        var masterBasic = playerSpellController.allSpells.Where(s => s.spelltier == SpellTier.Basic).ToList();
        var learnedBasic = playerSpellController.spellInstances.Select(i => i.spell).Where(s => s.spelltier == SpellTier.Basic).ToList();
        if (learnedBasic.Count < masterBasic.Count) return SpellTier.Basic;

        var masterAdvance = playerSpellController.allSpells.Where(s => s.spelltier == SpellTier.Advance).ToList();
        var learnedAdvance = playerSpellController.spellInstances.Select(i => i.spell).Where(s => s.spelltier == SpellTier.Advance).ToList();
        if (learnedAdvance.Count < masterAdvance.Count) return SpellTier.Advance;

        return SpellTier.Master;
    }

    private List<Spell> GetAvailableSpells(SpellTier tier)
    {
        var allTierSpells = playerSpellController.allSpells.Where(s => s.spelltier == tier);
        var learnedSpells = playerSpellController.spellInstances.Select(i => i.spell);
        return allTierSpells.Except(learnedSpells).ToList();
    }

    private void OnDestroy()
    {
        var xpScript = FindAnyObjectByType<ExperienceScript>();
        if (xpScript != null)
            xpScript.OnLevelUpEvent.RemoveListener(OnPlayerLevelUp);
    }
}
