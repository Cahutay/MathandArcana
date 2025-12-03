using UnityEngine;
[CreateAssetMenu(fileName = "StatusEffectsSO", menuName = "Scriptable Objects/StatusEffectsSO")]
public class StatusEffectsSO : ScriptableObject
{
    public StatusEffectType type;
    public int durationInTurns;
    public int potency;
}
public enum  StatusEffectType
{
    Burn,
    Stunned,
    Cold
}