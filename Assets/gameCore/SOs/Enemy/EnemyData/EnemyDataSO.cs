using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;   

[CreateAssetMenu(fileName = "EnemyDataSO", menuName = "Scriptable Objects/EnemyDataSO")]
public class EnemyDataSO : ScriptableObject
{
    public string enemyName;
    public GameObject enemyPrefab;
    public float Mhealth;
    public float damage;
    public footsprint footprint = new footsprint { width = 1, height = 1 };
    public int attackRange = 1;
    public EnemyBehaviorSO behavior;
    public int Xpdrop;

    [Header("Primary Attack")]
    [Tooltip("just to make range prioritize range abilities before movement. exception of natural range like echobat")]
    public EnemyAbilitySO attackAbility;
    [Header("Elemental Properties")]
    [Tooltip("Enemy's elemental type. Neutral means no weakness/resistance.")]
    public SpellElement enemyElement = SpellElement.Fire;
    public bool isNeutralElement = false;

}
[System.Serializable]
public struct footsprint
{
    public int width;
    public int height;

    public List<Vector3Int> getprints(Vector3Int origin)
    {
        var cells = new List<Vector3Int>();
        int xOff = width / 2;
        int yOff = height / 2;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                cells.Add(new Vector3Int(origin.x - xOff + x, origin.y - yOff + y, origin.z));
            }
        }
        return cells;
    }

}
