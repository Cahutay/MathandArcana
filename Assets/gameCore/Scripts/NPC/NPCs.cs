using UnityEngine;
using System.Collections.Generic;
[System.Serializable]
public class ConditionalDialogue
{
    public string conditionKey;          // e.g. "Quest_BanditCamp_Started"
    public bool requiredValue = true;    // does the flag need to be true or false?
    public DialogueNodeSO dialogueNode;  // the dialogue to use when condition is met
}

public class NPCs : MonoBehaviour
{
    [Header("NPC Identity")]
    public string npcID;
    public string npcName = "NPC";

    [Header("Dialogue")]
    [SerializeField] private DialogueNodeSO defaultDialogue;
    [SerializeField] private List<ConditionalDialogue> conditionalDialogues = new List<ConditionalDialogue>();

    
    [Header("UI Elements")]
    [SerializeField] private GameObject dialogueBubble; 

    private void Start()
    {
        if (dialogueBubble == null)
        {
            Transform bubble = transform.Find("Dialoguebubble"); 
            if (bubble != null)
                dialogueBubble = bubble.gameObject;
            else
                Debug.LogWarning($"NPC {npcID} has no Dialoguebubble child found.");
        }

        if (NPCManager.Instance != null)
        {
            NPCManager.Instance.RegisterNPC(this);
        }
    }

    private void OnDestroy()
    {
        if (NPCManager.Instance != null)
        {
            NPCManager.Instance.UnregisterNPC(this);
        }
    }

     public void Talk()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("Player not found!");
            return;
        }

        var playerFlags = player.GetComponent<PlayerFlags>();
        if (playerFlags == null)
        {
            Debug.LogWarning("PlayerFlags missing on player!");
            return;
        }

        DialogueNodeSO chosenDialogue = defaultDialogue;

        foreach (var condition in conditionalDialogues)
        {
            if (playerFlags.GetFlag(condition.conditionKey) == condition.requiredValue)
            {
                chosenDialogue = condition.dialogueNode;
                break;
            }
        }

        if (DialogueSystem.Instance != null && chosenDialogue != null)
        {
            DialogueSystem.Instance.StartDialogue(chosenDialogue, npcName);
        }
        else
        {
            Debug.LogWarning($"DialogueSystem not found or no dialogue assigned for NPC {npcID}");
        }
    }
    
    public void SetStartingDialogue(DialogueNodeSO newDialogue)
    {
        defaultDialogue = newDialogue;
        Debug.Log($"NPC {npcID} dialogue changed to: {(newDialogue != null ? newDialogue.name : "null")}");
    }
    
    public DialogueNodeSO GetStartingDialogue()
    {
        return defaultDialogue;
    }
}