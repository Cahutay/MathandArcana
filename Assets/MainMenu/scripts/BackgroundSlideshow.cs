using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class BackgroundSlideshow : MonoBehaviour
{
    public Sprite[] backgrounds;         // Array of images
    public float displayTime = 5f;       // Seconds before changing
    public float fadeDuration = 1f;      // Fade in/out time
    public Image backgroundImage;        // Main background image
    public Image fadeOverlay;            // Optional overlay for fade effect

    private int currentIndex = 0;

    void Start()
    {
        if (backgrounds.Length > 0)
        {
            backgroundImage.sprite = backgrounds[currentIndex];
            StartCoroutine(ChangeBackground());
        }
    }

    IEnumerator ChangeBackground()
    {
        while (true)
        {
            yield return new WaitForSeconds(displayTime);
            currentIndex = (currentIndex + 1) % backgrounds.Length;
            yield return StartCoroutine(FadeToNext(backgrounds[currentIndex]));
        }
    }

    IEnumerator FadeToNext(Sprite nextSprite)
    {
        // Fade out
        float t = 0;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Clamp01(t / fadeDuration);
            fadeOverlay.color = new Color(0, 0, 0, alpha);
            yield return null;
        }

        // Change image
        backgroundImage.sprite = nextSprite;

        // Fade in
        t = 0;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float alpha = 1 - Mathf.Clamp01(t / fadeDuration);
            fadeOverlay.color = new Color(0, 0, 0, alpha);
            yield return null;
        }
    }
}
