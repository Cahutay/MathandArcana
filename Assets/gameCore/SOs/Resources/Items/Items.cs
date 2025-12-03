using UnityEngine;
using System.Collections.Generic;
using TMPro;
[CreateAssetMenu(fileName = "Items", menuName = "Scriptable Objects/ItemSO")]
public class ItemSO : ScriptableObject
{
    public Sprite baseSprite;
    public operatorType symbol;
    public GameObject basePrefab;
}


public enum operatorType 
{
    add,
    subtract,
    multiply,
    divide
}
