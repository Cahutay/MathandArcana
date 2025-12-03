using UnityEngine;

public class DamageNumberManager : MonoBehaviour
{
    public static DamageNumberManager Instance { get; private set; }
    
    [SerializeField] private GameObject damageNumberPrefab;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    public void ShowDamage(float damage, Vector3 worldPosition)
    {
        if (damageNumberPrefab != null)
        {
            GameObject damageObj = Instantiate(damageNumberPrefab, worldPosition, Quaternion.identity);
            DamageNumber damageNumber = damageObj.GetComponent<DamageNumber>();
            if (damageNumber != null)
            {
                damageNumber.Initialize(damage, worldPosition);
            }
        }
        else
        {
            Debug.LogWarning("DamageNumberManager: No damage number prefab assigned!");
        }
    }
}