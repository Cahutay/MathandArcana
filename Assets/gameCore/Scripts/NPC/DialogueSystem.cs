using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;


public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private Image npcPortrait;
    [SerializeField] private TextMeshProUGUI npcNameText;
    [SerializeField] private TextMeshProUGUI npcDialogueText;
    [SerializeField] private Transform responseButtonContainer;
    [SerializeField] private GameObject responseButtonPrefab;
    [SerializeField] private AudioSource voiceSource;
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private RawImage videoDisplay;
    private AudioSource bgmController => GameObject.Find("BackgroundMusic")?.GetComponent<AudioSource>();
    
    [Header("Animation Settings")]
    [SerializeField] private float textSpeed = 0.05f;
    [SerializeField] private bool skipTextOnClick = true;
    
    private DialogueNodeSO currentNode;
    private string currentNPCName;
    private bool isTyping = false;
    private Coroutine typingCoroutine;
    private List<GameObject> activeButtons = new List<GameObject>();
    private Dictionary<string, bool> dialogueConditions = new Dictionary<string, bool>();

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (voiceSource == null)
        {
            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
        }
            
    }

    public void StartDialogue(DialogueNodeSO startNode, string npcName)
    {
        if (startNode == null)
        {
            Debug.LogError("Cannot start dialogue with null node!");
            return;
        }

        if (bgmController != null && voiceSource != null)
        {
            bgmController?.Pause();
        }

        currentNPCName = npcName;
        currentNode = startNode;
        
        dialoguePanel.SetActive(true);
        
        if (npcNameText != null)
            npcNameText.text = npcName;
        
        DisplayNode(startNode);
    }


    private void DisplayNode(DialogueNodeSO node)
    {
        if (node == null)
        {
            EndDialogue();
            return;
        }

        currentNode = node;

        if (voiceSource != null)
        {
            if (node.voiceClip != null)
            {
                voiceSource.clip = node.voiceClip;
                voiceSource.Stop();
                voiceSource.Play();
            }
            else
            {
                voiceSource.Stop();
            }

            if (videoPlayer != null && videoDisplay != null)
            {
                if (node.videoClip != null)
                {
                    videoPlayer.clip = node.videoClip;
                    videoPlayer.isLooping = true;
                    videoPlayer.Stop();

                    videoPlayer.targetTexture = new RenderTexture(1213, 480, 0);
                    videoDisplay.texture = videoPlayer.targetTexture;

                    videoDisplay.gameObject.SetActive(true);

                    videoPlayer.Play();
                }
                else
                {
                    videoPlayer.Stop();


                    videoDisplay.gameObject.SetActive(false);
                    videoDisplay.texture = null;
                }
            }
        }

        if (npcPortrait != null && node.npcPortrait != null)
        {
            npcPortrait.sprite = node.npcPortrait;
            npcPortrait.enabled = true;
        }
        else if (npcPortrait != null)
        {
            npcPortrait.enabled = false;
        }

        ClearResponseButtons();

        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);

        typingCoroutine = StartCoroutine(TypeText(node.npcText, node));
    }
    
    private void ApplyNodeFlag(DialogueNodeSO node)
    {
        if (node == null || string.IsNullOrEmpty(node.onCompleteFlagKey))
            return;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        var playerFlags = player.GetComponent<PlayerFlags>();
        if (playerFlags == null) return;

        playerFlags.SetFlag(node.onCompleteFlagKey, node.onCompleteFlagValue);
    }


    private IEnumerator TypeText(string text, DialogueNodeSO node)
    {
        isTyping = true;
        ApplyNodeFlag(node);
       if (node.startsQuest)
        {
            QuestData newQuest = new QuestData
            {
                questID = node.questID,
                questTitle = node.questTitle,
                questDescription = node.questDescription,
                isActive = true,
                objectives = new List<QuestObjective>()
            };

            newQuest.rewardXP = node.rewardXP;
            newQuest.rewardSpell = node.rewardSpell;
            newQuest.useSpellSelectionUI = node.useSpellSelectionUI;
            newQuest.completionFlagKey = node.onQuestCompleteFlagKey;
            newQuest.completionFlagValue = node.onQuestCompleteFlagValue;

            if (node.questObjectives != null)
            {
                foreach (var o in node.questObjectives)
                {
                    QuestObjective copy = new QuestObjective
                    {
                        targetKeyword = o.targetKeyword,
                        targetName = o.targetName,
                        requiredCount = o.requiredCount,
                        currentCount = 0
                    };
                    newQuest.objectives.Add(copy);
                }
            }

            if (QuestManager.Instance != null)
                QuestManager.Instance.AddQuest(newQuest);
        }

        npcDialogueText.text = "";
        
        foreach (char c in text)
        {
            npcDialogueText.text += c;
            yield return new WaitForSeconds(textSpeed);
        }
        
        isTyping = false;
        
        if (node.autoContinue)
        {

            float waitTime = node.autoContinueDelay;
            if (node.voiceClip != null)
            waitTime = Mathf.Max(waitTime, node.voiceClip.length);

            yield return new WaitForSeconds(waitTime);
            if (node.playerResponses.Count > 0 && node.playerResponses[0].nextNode != null)
            {
                DisplayNode(node.playerResponses[0].nextNode);
            }
            else
            {
                EndDialogue();
            }
        }
        else if (node.isEndNode)
        {
            CreateEndButton();
        }
        else
        {
            CreateResponseButtons(node.playerResponses);
        }
    }

    public void SkipTyping()
    {
        if (skipTextOnClick && isTyping && currentNode != null)
        {
            if (typingCoroutine != null)
                StopCoroutine(typingCoroutine);
                
            npcDialogueText.text = currentNode.npcText;
            isTyping = false;
            
            if (currentNode.isEndNode)
            {
                CreateEndButton();
            }
            else if (!currentNode.autoContinue)
            {
                CreateResponseButtons(currentNode.playerResponses);
            }
        }
    }

    private void CreateResponseButtons(List<DialogueResponse> responses)
    {
        ClearResponseButtons();
        
        foreach (var response in responses)
        {
            Debug.Log($"[Dialogue] Creating button for response: {response.responseText}");
            if (!string.IsNullOrEmpty(response.conditionKey))
{
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                var flags = player.GetComponent<PlayerFlags>();
                if (flags != null)
                {
                    bool flagValue = flags.GetFlag(response.conditionKey);
                    if (!flagValue)
                        continue; // hide response
                }
            }
        }
            
            GameObject buttonObj = Instantiate(responseButtonPrefab, responseButtonContainer);
            activeButtons.Add(buttonObj);
            
            TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
                buttonText.text = response.responseText;
            
            Button button = buttonObj.GetComponent<Button>();
            if (button != null)
            {
                DialogueNodeSO nextNode = response.nextNode;
                DialogueResponse capturedResponse = response;
                button.onClick.AddListener(() => OnResponseSelected(nextNode, capturedResponse));

            }
        }
    }

    private void CreateEndButton()
    {
        ClearResponseButtons();
        
        GameObject buttonObj = Instantiate(responseButtonPrefab, responseButtonContainer);
        activeButtons.Add(buttonObj);
        
        TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null)
            buttonText.text = "End Conversation";
        
        Button button = buttonObj.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(() => EndDialogue());
        }
    }

 private void OnResponseSelected(DialogueNodeSO nextNode, DialogueResponse response)
{
    if (isTyping)
        return;

    
    if (!string.IsNullOrEmpty(response.setFlagKey))
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var playerFlags = player.GetComponent<PlayerFlags>();
            if (playerFlags != null)
            {
                playerFlags.SetFlag(response.setFlagKey, response.setFlagValue);
            }
        }
    }

    DisplayNode(nextNode);
}

    private void ClearResponseButtons()
    {
        foreach (var button in activeButtons)
        {
            Destroy(button);
        }
        activeButtons.Clear();
    }

   public void EndDialogue()
    {
        ClearResponseButtons();

        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);

        if (videoPlayer != null)
            videoPlayer.Stop();

        if (videoDisplay != null)
        {
            videoDisplay.gameObject.SetActive(false);
            videoDisplay.texture = null;
        }

        if (currentNode != null)
        {
            if (currentNode.rewardXP > 0 ||
                currentNode.rewardSpell != null ||
                currentNode.useSpellSelectionUI)
            {
                QuestManager.Instance?.GiveDialogueReward(currentNode);
            }
        }

        dialoguePanel.SetActive(false);
        currentNode = null;
        isTyping = false;
        bgmController?.UnPause();
        voiceSource.Stop();
    }


    public void SetCondition(string key, bool value)
    {
        dialogueConditions[key] = value;
    }

    public bool GetCondition(string key)
    {
        return dialogueConditions.ContainsKey(key) && dialogueConditions[key];
    }

    public void ClearConditions()
    {
        dialogueConditions.Clear();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) && dialoguePanel.activeSelf)
        {
            SkipTyping();
        }
    }
}