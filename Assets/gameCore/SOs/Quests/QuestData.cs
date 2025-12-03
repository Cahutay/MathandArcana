using System.Collections.Generic;
using UnityEngine;
public enum QuestState
{
    InProgress,
    ReadyToTurnIn,
    Completed
}

[System.Serializable]
public class QuestData
{
    public string questID;
    public string questTitle;
    public string questDescription;
    public bool isActive;
    public List<QuestObjective> objectives = new();

    public int rewardXP;
    public Spell rewardSpell;
    public bool useSpellSelectionUI;
    public string completionFlagKey;
    public bool completionFlagValue;

    public QuestState state = QuestState.InProgress;

    public bool IsAllObjectivesComplete() => objectives.TrueForAll(o => o.IsComplete);
}


