using UnityEngine;
using System.Collections.Generic;

public class NPCManager : MonoBehaviour
{
    public static NPCManager Instance { get; private set; }
    
    [SerializeField] private List<NPCs> npcs = new List<NPCs>();

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public bool IsNPCAtTile(Vector3Int cellPos)
    {
        TileDataSO tileData = TileManager.Instance.callRep(cellPos);
        return tileData != null && tileData.isNPC && !string.IsNullOrEmpty(tileData.npcID);
    }


    public string GetNPCIDAtTile(Vector3Int cellPos)
    {
        TileDataSO tileData = TileManager.Instance.callRep(cellPos);
        if (tileData != null && tileData.isNPC)
        {
            return tileData.npcID;
        }
        return null;
    }


    public void TalkToNPC(Vector3Int cellPos)
    {
        TileDataSO tileData = TileManager.Instance.callRep(cellPos);
        
        if (tileData == null)
        {
            Debug.LogWarning($"No tile data found at position {cellPos}");
            return;
        }

        if (!tileData.isNPC)
        {
            Debug.LogWarning($"The tile at {cellPos} is not an NPC tile.");
            return;
        }

        if (string.IsNullOrEmpty(tileData.npcID))
        {
            Debug.LogWarning($"NPC tile at {cellPos} has no npcID assigned.");
            return;
        }

        string npcID = tileData.npcID;
        NPCs npc = npcs.Find(n => n.npcID == npcID);
        
        if (npc != null)
        {
            Debug.Log($"Starting dialogue with NPC: {npcID}");
            npc.Talk();
        }
        else
        {
            Debug.LogWarning($"No NPC found with ID: {npcID}. Make sure the NPC is added to the NPCManager's list.");
        }
    }


    public NPCs GetNPCByID(string npcID)
    {
        return npcs.Find(n => n.npcID == npcID);
    }


    public void RegisterNPC(NPCs npc)
    {
        if (npc != null && !npcs.Contains(npc))
        {
            npcs.Add(npc);
            Debug.Log($"Registered NPC: {npc.npcID}");
        }
    }


    public void UnregisterNPC(NPCs npc)
    {
        if (npc != null && npcs.Contains(npc))
        {
            npcs.Remove(npc);
            Debug.Log($"Unregistered NPC: {npc.npcID}");
        }
    }
}