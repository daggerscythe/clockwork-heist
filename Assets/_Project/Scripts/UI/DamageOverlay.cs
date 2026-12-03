using UnityEngine;
using UnityEngine.UI;

// flashes red when a guard lands a hit and keeps a red edge on screen while health is low
public class DamageOverlay : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Image lowHealthImage; // red edge that stays while health is low
    [SerializeField] private Image hitFlash; // same red edge on top that flashes on every hit
    [SerializeField, Range(0f, 1f)] private float lowHealth = 0.3f; // health fraction below which the red edge stays
    [SerializeField] private float flashTime = 0.4f; // real s a hit flash takes to fade out

    private float flashAlpha; // how strong the flash is when it starts which is the alpha set on its image

    // remember the flash strength and start with both hidden
    private void Awake()
    {
        flashAlpha = hitFlash.color.a;
        SetAlpha(hitFlash, 0f);
        lowHealthImage.enabled = false;
    }

    // the low health edge follows the health and the flash fades from the last hit
    private void Update()
    {
        float health = playerHealth.HealthFraction;
        lowHealthImage.enabled = health > 0f && health < lowHealth;

        // fades in real time so slow motion doesn't stretch it
        float fade = 1f - (Time.unscaledTime - playerHealth.LastHitTime) / flashTime;
        SetAlpha(hitFlash, flashAlpha * Mathf.Clamp01(fade));
    }

    // changes only how see through an image is
    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }
}