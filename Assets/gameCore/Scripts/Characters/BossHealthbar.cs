using UnityEngine;
using UnityEngine.UI;

public class BossHealthbar : MonoBehaviour
{
    [SerializeField] private Slider slider;
    [SerializeField] private GameObject root;

    private void Awake()
    {
        if (root == null)
            root = gameObject;
    }

    public void SetHealth(float current, float max)
    {
        if (slider != null)
            slider.value = current / max;
    }

    public void Show()
    {
        if (root != null)
            root.SetActive(true);
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }
}
