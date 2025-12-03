using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SpellDatabase", menuName = "Game/Spell Database")]
public class SpellDatabase : ScriptableObject
{
    [Header("All Spells in the Game")]
    public List<Spell> allSpells = new List<Spell>();
}
