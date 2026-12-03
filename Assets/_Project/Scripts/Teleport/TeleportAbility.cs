using UnityEngine;

// hold right click to aim and let go to teleport anywhere out of lamplight
[RequireComponent(typeof(PlayerController))]
public class TeleportAbility : MonoBehaviour
{
    [SerializeField] private GameSettings settings;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private AbilityWheel wheel;
    [SerializeField] private Renderer marker;
    [SerializeField] private Material legalMaterial; // green
    [SerializeField] private Material illegalMaterial; // red

    private const float ShadowStep = 0.1f; // m between the checks back along the aim when aiming at a ceiling or into the air
    private const float FloorFacing = 0.5f; // a surface that faces up more than this is a floor and not a wall
    private const float MinAirDistance = 2f; // m closest point of the aim that is checked for a floor below so the player never hops a step

    private PlayerController player;
    private CharacterController controller;
    private PlayerControls controls;
    private int solidMask; // everything the player can bump into
    private bool isLegal;
    private bool landsOnFloor; // false when the target is on a wall or in the air so the player can grab a ledge there
    private Vector3 targetCenter; // where the middle of the capsule would end up
    private float readyTime; // game time when teleport can be used again

    // true while right click is held to aim
    public bool IsAiming { get; private set; }

    // share of the cooldown still left from 1 right after a teleport to 0 when it is ready
    public float CooldownLeft => Mathf.Clamp01((readyTime - Time.time) / Cooldown);

    // s between teleports after the cooldown upgrade
    private float Cooldown => settings.teleportCooldown - RunState.UpgradeLevel(Upgrade.TeleportCooldown) * settings.cooldownUpgrade;

    // m teleport reaches after the range upgrade
    private float MaxDistance => settings.teleportMaxDistance + RunState.UpgradeLevel(Upgrade.TeleportRange) * settings.rangeUpgrade;

    // grab components and build the layer masks
    private void Awake()
    {
        player = GetComponent<PlayerController>();
        controller = GetComponent<CharacterController>();
        solidMask = ~LayerMask.GetMask("Player", "ShadowVolume", "Ignore Raycast", "Interactable");
        marker.gameObject.SetActive(false);
    }

    // input is created in the player controller awake so it is read here
    private void Start()
    {
        controls = player.Controls;
    }

    // never leave time slowed if this gets turned off mid aim
    private void OnDisable()
    {
        if (IsAiming) StopAim();
    }

    // aim while right click is held when teleport is the picked ability
    private void Update()
    {
        if (!IsAiming && wheel.Selected == Ability.Teleport && !wheel.IsOpen && controls.Player.AimUse.WasPressedThisFrame())
            StartAim();
        if (!IsAiming) return;

        // left click cancels without teleporting
        if (controls.Player.Attack.WasPressedThisFrame())
        {
            StopAim();
            return;
        }

        FindTarget();
        ShowMarker();

        // letting go of right click teleports only when the target is legal
        if (!controls.Player.AimUse.IsPressed())
        {
            if (isLegal) Teleport();
            StopAim();
        }
    }

    // slows time and shows the marker
    private void StartAim()
    {
        IsAiming = true;
        TimeScaleManager.Instance.Request(this, settings.aimTimeScale);
        marker.gameObject.SetActive(true);
    }

    // puts time back to normal and hides the marker
    private void StopAim()
    {
        IsAiming = false;
        TimeScaleManager.Instance.Release(this);
        marker.gameObject.SetActive(false);
    }

    // works out where the player would land which is always on a surface or right against one
    private void FindTarget()
    {
        Vector3 origin = cameraTransform.position;
        Vector3 direction = cameraTransform.forward;
        bool ready = Time.time >= readyTime;
        bool hitSomething = Physics.Raycast(origin, direction, out RaycastHit hit, MaxDistance, solidMask, QueryTriggerInteraction.Ignore);
        isLegal = false;
        landsOnFloor = true;

        // a floor or wall the aim hits is the spot and it only counts in shadow
        if (hitSomething && hit.normal.y >= -FloorFacing)
        {
            landsOnFloor = hit.normal.y > FloorFacing;
            bool fits = TeleportSpot.Find(hit, controller.radius, controller.height, solidMask, out targetCenter);
            if (!fits) targetCenter = SurfaceSpot(hit);
            isLegal = ready && fits && InShadow(targetCenter);
            return;
        }

        // aimed at a ceiling or into the air so the player lands on the floor under the farthest point of the aim with a dark floor below
        float reach = hitSomething ? hit.distance : MaxDistance;
        for (float distance = reach - controller.radius; distance > MinAirDistance; distance -= ShadowStep)
        {
            if (!DropToFloor(origin + direction * distance, out Vector3 landing) || !InShadow(landing)) continue;
            targetCenter = landing;
            isLegal = ready;
            return;
        }

        // nowhere dark to land so the red marker sits on the floor under the end of the aim
        Vector3 end = origin + direction * (reach - controller.radius);
        if (!DropToFloor(end, out targetCenter)) targetCenter = end;
    }

    // the standing spot on the floor straight below a point or false when there is no floor the capsule fits on
    private bool DropToFloor(Vector3 point, out Vector3 center)
    {
        center = point;
        if (!Physics.Raycast(point, Vector3.down, out RaycastHit floor, MaxDistance, solidMask, QueryTriggerInteraction.Ignore)) return false;
        if (floor.normal.y <= FloorFacing) return false;
        return TeleportSpot.Find(floor, controller.radius, controller.height, solidMask, out center);
    }

    // where the red marker sits against a surface without sinking into it
    private Vector3 SurfaceSpot(RaycastHit hit)
    {
        float lift = Mathf.Max(0f, hit.normal.y) * (controller.height / 2f - controller.radius);
        return hit.point + hit.normal * controller.radius + Vector3.up * lift;
    }

    // true when no part of the capsule at this center touches lamplight
    private bool InShadow(Vector3 center)
    {
        Vector3 toEnd = Vector3.up * (controller.height / 2f - controller.radius);
        return !Lamplight.IsLit(center) && !Lamplight.IsLit(center + toEnd) && !Lamplight.IsLit(center - toEnd);
    }

    // moves the marker to the target and colors it green or red
    private void ShowMarker()
    {
        // a unity capsule is 1 m wide and 2 m tall at scale 1
        marker.transform.position = targetCenter;
        marker.transform.localScale = new Vector3(controller.radius * 2f, controller.height / 2f, controller.radius * 2f);
        marker.sharedMaterial = isLegal ? legalMaterial : illegalMaterial;
    }

    // moves the player so their feet land under the target and starts the cooldown
    private void Teleport()
    {
        player.TeleportTo(targetCenter - Vector3.up * (controller.height / 2f));
        Sfx.Flat(Sfx.Bank.teleportWhoosh);
        readyTime = Time.time + Cooldown;

        // arriving on a wall or in the air grabs a ledge in front like the player reached for it
        if (!landsOnFloor) player.TryVault();
    }
}