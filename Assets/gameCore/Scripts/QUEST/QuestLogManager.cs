using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class QuestLogManager : MonoBehaviour
{
    public static QuestLogManager Instance { get; private set; }

    [Header("UI Elements")]
    [SerializeField] private GameObject questLogPanel;
    [SerializeField] private TextMeshProUGUI questTitleText;
    [SerializeField] private TextMeshProUGUI questDescriptionText;
    [SerializeField] private TextMeshProUGUI questObjectivesText;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        if (questLogPanel != null)
            questLogPanel.SetActive(false);
    }

    public void ShowQuest(QuestData quest)
    {
        Debug.Log($"QuestLogManager: showing {quest.objectives?.Count ?? 0} objectives.");

        if (quest == null) return;

        questLogPanel.SetActive(true);

        if (questTitleText != null)
            questTitleText.text = quest.questTitle;

        if (questDescriptionText != null)
            questDescriptionText.text = quest.questDescription;

        if (questObjectivesText != null)
        {
            string objectiveList = "";
            if (quest.objectives != null && quest.objectives.Count > 0)
            {
                foreach (var obj in quest.objectives)
                {
                    string target = !string.IsNullOrEmpty(obj.targetKeyword)
                        ? obj.targetKeyword
                        : obj.targetName;
                    if (string.IsNullOrEmpty(target)) target = "Objective";

                    objectiveList += $"- {target}: {obj.currentCount}/{obj.requiredCount}\n";
                }
            }
            else
            {
                objectiveList = "- (no objectives)";
            }

            questObjectivesText.text = objectiveList;
        }
    }


    public void HideQuest()
    {
        if (questLogPanel != null)
            questLogPanel.SetActive(false);
    }

    public void HideQuest(QuestData quest)
    {
        if (questTitleText != null)
            questTitleText.text = "";
        if (questDescriptionText != null)
            questDescriptionText.text = "";
        if (questObjectivesText != null)
            questObjectivesText.text = "";
    }

    public void ClearUI()
    {
        HideQuest(null);
        gameObject.SetActive(false);
    }
}