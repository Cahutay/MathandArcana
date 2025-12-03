using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    public GameObject actionMenu;
    public GameObject closeBlocker;
    public GameObject SBslotpanelGrp;
    public GameObject spellbargrp;
    public GameObject confirmbtn;
    public Spellbar spellbar;
    
    private void Awake()
    {
        spellbar = spellbargrp.GetComponent<Spellbar>();
        Instance = this;
        
    }
}
