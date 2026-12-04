using UnityEngine;

// the great bell that the clock strikes on a timer and that rings for anything that hits it which calls guards over and opens the vault time lock
public class Bell : MonoBehaviour
{
    [SerializeField] private Transform noisePoint; // floor spot under the bell where guards come to look
    [SerializeField] private float noiseRadius = 14f; // m from the noise point guards hear a struck bell
    [SerializeField] private float clockInterval = 60f; // s between the clock's own strikes which guards ignore and 0 for none
    [SerializeField] private float strikeCooldown = 3f; // s after a toll before the bell rings again
    [SerializeField] private AudioClip tollSound; // the deep toll
    [SerializeField] private float tollRange = 60f; // m the toll can be heard
    [SerializeField] private float swingAngle = 6f; // degrees the bell swings out right after a toll
    [SerializeField] private float swingPeriod = 2.5f; // s for one swing there and back
    [SerializeField] private float swingFade = 3f; // s for the swing to die down to about a third

    private Quaternion restRotation; // hanging still
    private float nextClockTime; // game time of the clock's next strike

    // game time of the last toll from the clock or a hit
    public float LastTollTime { get; private set; } = -1000f;

    // remember the still pose
    private void Awake()
    {
        restRotation = transform.localRotation;
    }

    // the first clock strike comes a full interval after the floor starts
    private void Start()
    {
        nextClockTime = Time.time + clockInterval;
    }

    // the clock strikes on its own and the bell swings out after every toll
    private void Update()
    {
        if (clockInterval > 0f && Time.time >= nextClockTime)
        {
            nextClockTime = Time.time + clockInterval;
            if (Time.time >= LastTollTime + strikeCooldown) Toll();
        }

        // game time so the swing slows while aiming and stops in camera pans
        float since = Time.time - LastTollTime;
        float angle = swingAngle * Mathf.Exp(-since / swingFade) * Mathf.Sin(since * 2f * Mathf.PI / swingPeriod);
        transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, angle);
    }

    // something hit the bell so it rings and every guard in earshot comes to see why
    public void Strike()
    {
        if (Time.time < LastTollTime + strikeCooldown) return;
        Toll();
        Noise.Make(noisePoint.position, noiseRadius);
    }

    // one deep toll heard across the floor
    private void Toll()
    {
        LastTollTime = Time.time;
        Sfx.At(tollSound, transform.position, tollRange);
    }
}