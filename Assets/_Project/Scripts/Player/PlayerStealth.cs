using UnityEngine;

// reports how loud the player is and how easy they are to spot
[RequireComponent(typeof(PlayerController))]
public class PlayerStealth : MonoBehaviour
{
    [SerializeField] private GameSettings settings;

    private const float HeadBelowTop = 0.2f; // m from the top of the capsule to the eyes
    private const float FeetLift = 0.1f; // m above the feet the look for the floor starts
    private const float FloorSearch = 0.5f; // m below the feet a floor still counts as the one the player stands on

    private PlayerController player;
    private CharacterController controller;
    private int floorMask; // floors the player can stand on

    // how far away enemies can hear player
    public float NoiseRadius { get; private set; }

    // how many times longer enemies take to spot the player right now
    public float DetectTimeMultiplier { get; private set; }

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        controller = GetComponent<CharacterController>();
        floorMask = ~LayerMask.GetMask("Player", "ShadowVolume", "Ignore Raycast", "Interactable", "Enemy");
    }

    // work out the noise and visibility every frame
    private void Update()
    {
        NoiseRadius = GetNoiseRadius();
        DetectTimeMultiplier = GetDetectTimeMultiplier();

        // footsteps reach every guard inside the noise radius
        if (NoiseRadius > 0f) Noise.Make(transform.position, NoiseRadius);
    }

    // standing still is silent and moving depends on movement
    private float GetNoiseRadius()
    {
        if (!player.IsMoving) return 0f;
        if (player.IsCrouching) return settings.noiseCrouch;
        if (player.IsSprinting) return settings.noiseSprint;

        // the quieter walk upgrade makes walking heard from less far away
        return RunState.UpgradeLevel(Upgrade.QuieterWalk) > 0 ? settings.quietWalkNoise : settings.noiseWalk;
    }

    // shadow and crouching make the player slower to spot and sprinting makes them faster
    private float GetDetectTimeMultiplier()
    {
        float multiplier = IsInShadow() ? settings.darkTimeMultiplier : 1f;
        if (player.IsCrouching) multiplier *= settings.crouchTimeMultiplier;
        else if (player.IsSprinting) multiplier *= settings.sprintTimeMultiplier;
        return multiplier;
    }

    // true when the floor under the player is out of lamplight like the purple tint shows and in the air when no lamp reaches the head or chest
    private bool IsInShadow()
    {
        Vector3 feet = transform.position + Vector3.up * FeetLift;
        if (Physics.Raycast(feet, Vector3.down, out RaycastHit floor, FloorSearch, floorMask, QueryTriggerInteraction.Ignore))
            return !Lamplight.LightsSurface(floor.point, floor.normal);

        Vector3 chest = transform.position + Vector3.up * (controller.height / 2f);
        Vector3 head = transform.position + Vector3.up * (controller.height - HeadBelowTop);
        return !Lamplight.IsLit(chest) && !Lamplight.IsLit(head);
    }

    // draws the noise ring in the scene view when selected
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, NoiseRadius);
    }
}