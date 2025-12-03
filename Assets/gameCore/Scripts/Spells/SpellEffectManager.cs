using System.Collections.Generic;
using UnityEngine;

public class SpellEffectManager : MonoBehaviour
{
    [SerializeField] StatusEffectsSO burnEffectSO;
    [SerializeField] StatusEffectsSO staggerEffectSO;
    [SerializeField] StatusEffectsSO stunEffectSO;
    public Dictionary<SpellElement, StatusEffectsSO> statusEffectmap;


    private void Awake()
    {
        statusEffectmap = new Dictionary<SpellElement, StatusEffectsSO>{
            { SpellElement.Fire, burnEffectSO },
            { SpellElement.Ice, staggerEffectSO },
            { SpellElement.Nature, stunEffectSO }
            };

        // Debug log to check if SOs are assigned
        Debug.Log($"SpellEffectManager initialized. Burn: {burnEffectSO?.name ?? "NULL"}, Stagger: {staggerEffectSO?.name ?? "NULL"}, Stun: {stunEffectSO?.name ?? "NULL"}");
    }
    public  StatusEffectsSO GetEffectFromElement(SpellElement element)
    {
        var effect = statusEffectmap.TryGetValue(element, out var result) ? result : null;
        Debug.Log($"GetEffectFromElement({element}) = {effect?.name ?? "NULL"}");
        return effect;
    }   

}
