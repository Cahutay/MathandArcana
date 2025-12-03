using UnityEngine;
using System.Collections.Generic;

public class PlayerFlags : MonoBehaviour
{
    private static PlayerFlags instance;

    private Dictionary<string, bool> flags = new Dictionary<string, bool>();

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); 
        }
        else
        {
            Destroy(gameObject); 
        }
    }

    public void SetFlag(string key, bool value)
    {
        flags[key] = value;
    }

    public bool GetFlag(string key)
    {
        return flags.ContainsKey(key) && flags[key];
    }

    public Dictionary<string, bool> GetAllFlags() => flags;
}
