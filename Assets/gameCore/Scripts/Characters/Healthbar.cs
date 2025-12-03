using UnityEngine;
using UnityEngine.UI;

public class Healthbar : MonoBehaviour

{
    [SerializeField] private Slider Slider;
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0, 0.5f, 0);


    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void UpdateHealthbar(float currentHealth, float maxHealth)
    {
        if (Slider != null)
            Slider.value = currentHealth / maxHealth;
    }


    void Update()
    {
        if (target != null)
        {
            transform.position = target.position + targetOffset;
        }
    }
}
