using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    private List<QuestData> activeQuests = new List<QuestData>();

    public delegate void QuestUpdated(QuestData quest);
    public event QuestUpdated OnQuestUpdated;

    [SerializeField] private SpellSelectionUI spellSelectionUI;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void AddQuest(QuestData quest)
    {
        Debug.Log($"QuestManager.AddQuest: {quest.questTitle} has {quest.objectives.Count} objectives.");
        if (!activeQuests.Contains(quest))
        {
            activeQuests.Add(quest);
            quest.isActive = true;
            Debug.Log($"Quest started: {quest.questTitle}");
            QuestLogManager.Instance.ShowQuest(quest);
        }
    }

    public void EnemyDefeated(string enemyName)
    {
        foreach (var quest in activeQuests)
        {
            bool updated = false;

            foreach (var objective in quest.objectives)
            {
                if (!objective.IsComplete && objective.MatchesEnemy(enemyName))
                {
                    objective.IncrementProgress();
                    updated = true;
                }
            }

            if (updated)
            {
                QuestLogManager.Instance?.ShowQuest(quest);

                if (quest.IsAllObjectivesComplete())
                CompleteQuest(quest);
            }
        }
    }
    private void CompleteQuest(QuestData quest)
        {
            if (!quest.isActive || quest.IsAllObjectivesComplete() == false)
                return;

            quest.state = QuestState.ReadyToTurnIn;
            Debug.Log($"Quest '{quest.questTitle}' ready to turn in!");

            if (!string.IsNullOrEmpty(quest.completionFlagKey))
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    var flags = player.GetComponent<PlayerFlags>();
                    if (flags != null)
                    {
                        flags.SetFlag(quest.completionFlagKey, quest.completionFlagValue);
                        Debug.Log($"Set flag '{quest.completionFlagKey}' to {quest.completionFlagValue}");
                    }
                }
            }

            QuestLogManager.Instance?.ShowQuest(quest);
        }



    public List<QuestData> GetActiveQuests()
    {
        return activeQuests;
    }

    public void GiveDialogueReward(DialogueNodeSO node)
{
    var controller = FindAnyObjectByType<PlayerSpellController>();
    var xpScript = FindAnyObjectByType<ExperienceScript>();

    if (node.rewardXP > 0 && xpScript != null)
    {
        xpScript.AddExperience(node.rewardXP);
        Debug.Log($"[QuestReward] Gave {node.rewardXP} XP from turn-in dialogue.");
    }

    if (node.useSpellSelectionUI && spellSelectionUI != null && controller != null)
    {
        spellSelectionUI.ShowSpellChoices(
            node.rewardSpell != null ? new List<Spell> { node.rewardSpell } : controller.allSpells,
            chosen =>
            {
                if (chosen != null)
                {
                    controller.spellInstances.Add(new SpellInstance(chosen));
                    SpellbookUI.Instance?.RefreshPage();
                    Debug.Log($"[QuestReward] Player chose spell '{chosen.spellName}' as dialogue reward.");
                }
            });
    }
    else if (node.rewardSpell != null && controller != null)
    {
        bool known = controller.spellInstances.Exists(si => si.spell == node.rewardSpell);
        if (!known)
        {
            controller.spellInstances.Add(new SpellInstance(node.rewardSpell));
            SpellbookUI.Instance?.RefreshPage();
            Debug.Log($"[QuestReward] Granted fixed spell: {node.rewardSpell.spellName}");
        }
    }

    var quest = activeQuests.Find(q => q.questID == node.questID);
        if (quest != null)
        {
            quest.state = QuestState.Completed;
            quest.isActive = false;
            Debug.Log($"[QuestManager] Quest '{quest.questTitle}' completed and cleared.");
            activeQuests.Remove(quest);
            QuestLogManager.Instance?.HideQuest(quest);
            QuestLogManager.Instance?.ClearUI();

        }
    
        if (!string.IsNullOrEmpty(node.onQuestCompleteFlagKey))
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var flags = player.GetComponent<PlayerFlags>();
            if (flags != null)
                flags.SetFlag(node.onQuestCompleteFlagKey, false);
        }
    }
    Debug.Log($"[QuestReward] QuestLogManager.Instance = {QuestLogManager.Instance != null}, quest = {(quest != null ? quest.questTitle : "null")}");
    QuestLogManager.Instance?.HideQuest();
    QuestLogManager.Instance?.ClearUI();
}

}
