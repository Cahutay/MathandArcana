using UnityEngine;
using UnityEngine.UI;

public class LoadingBarAnimation : MonoBehaviour
{
    [Header("Slider Reference")]
    public Slider slider; // The slider you want to track

    [Header("Animated Sprite Settings")]
    public Sprite[] frames;    // Frames of your animated sprite
    public Image targetImage;  // The Image component to display frames

    void Update()
    {
        if (slider == null || frames == null || frames.Length == 0 || targetImage == null)
            return;

        // Map slider value (0-1) to frame index
        int frameIndex = Mathf.FloorToInt(slider.value * (frames.Length - 1));
        frameIndex = Mathf.Clamp(frameIndex, 0, frames.Length - 1);

        // Apply the sprite
        targetImage.sprite = frames[frameIndex];
    }
}
