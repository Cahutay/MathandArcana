using UnityEngine;
using UnityEngine.Video;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "DialogueNode", menuName = "Dialogue/Dialogue Node")]
public class DialogueNodeSO : ScriptableObject
{
    [Header("NPC Dialogue")]
    [TextArea(3, 6)]
    public string npcText;

    [Header("NPC Portrait")]
    [Tooltip("Portrait sprite for this dialogue line")]
    public Sprite npcPortrait;

    [Header("Voice/Sound")]
    public AudioClip voiceClip;
    
    [Header("Video")]
    public VideoClip videoClip;
    public bool loopVideo = false;

    [Header("Player Responses")]
    public List<DialogueResponse> playerResponses = new List<DialogueResponse>();
    
    [Header("Flag on Completion (optional)")]
    public string onCompleteFlagKey = "";
    public bool onCompleteFlagValue = true;

    [Header("Quest Trigger (optional)")]
    public bool startsQuest = false;
    public string questID;
    public string questTitle;
    [TextArea(2, 4)] public string questDescription;
    public List<QuestObjective> questObjectives = new List<QuestObjective>();

    [Header("Quest Rewards (optional)")]
    public int rewardXP = 0;
    public Spell rewardSpell;
    public bool useSpellSelectionUI = false;
    [Tooltip("Flag set when quest completed")]
    public string onQuestCompleteFlagKey = "";
    public bool onQuestCompleteFlagValue = true;

    [Header("Settings")]
    public bool isEndNode = false;


    
    [Tooltip("If true, automatically continue without player input")]
    public bool autoContinue = false;
    
    [Tooltip("Delay before auto-continue (if autoContinue is true)")]
    public float autoContinueDelay = 2f;
}

[System.Serializable]
public class DialogueResponse
{
    [TextArea(2, 4)]
    public string responseText;

    public DialogueNodeSO nextNode;

    [Tooltip("Optional: Condition required for this response to appear")]
    public string conditionKey = "";

    [Header("Flag Setting (optional)")]
    public string setFlagKey = "";
    public bool setFlagValue = true;
}