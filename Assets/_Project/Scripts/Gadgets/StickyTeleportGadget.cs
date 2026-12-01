using UnityEngine;

// teleports the player wherever it lands if they fit there and rides carriers and guards until they set it down or sticks to be picked up again
public class StickyTeleportGadget : ThrownGadget, ICarrierRider
{
    [SerializeField] private Collider pickupCollider; // off while flying so e can only find it after it lands
    [SerializeField] private Renderer outline; // ring around the orb that shows through walls
    [SerializeField] private Color movingColor = new Color(0.55f, 0.82f, 1f); // outline while it flies or rides along
    [SerializeField] private Color stuckColor = new Color(0.9f, 0.22f, 0.18f); // outline once it is stuck where the player can't go

    private const float FloorGap = 0.05f; // m the player is set down above the floor
    private const float BesideBody = 0.9f; // m to the side of a fallen guard the player lands
    private const float FloorSearch = 2f; // m down to look for floor beside a fallen guard

    private PlayerController player;
    private CharacterController playerBody;
    private EnemyHealth ridingGuard; // guard it is stuck to who sets it off once he falls
    private MaterialPropertyBlock outlineColor; // color for this orb's outline only

    // given back to the inventory as a sticky teleport
    protected override Ability Kind => Ability.StickyTeleport;

    // grab the player parts after the base finds the player and start with the moving outline
    protected override void Awake()
    {
        base.Awake();
        player = playerObject.GetComponent<PlayerController>();
        playerBody = playerObject.GetComponent<CharacterController>();
        outlineColor = new MaterialPropertyBlock();
        SetOutline(movingColor);
    }

    // waits for the guard it rides to go down and for his body to hit the floor
    private void LateUpdate()
    {
        if (ridingGuard == null || !ridingGuard.IsDown || Time.time < ridingGuard.DownTime + EnemyHealth.FallTime) return;
        EnemyHealth guard = ridingGuard;
        ridingGuard = null;

        // its own pickup collider must not block the spot it checks
        pickupCollider.enabled = false;
        if (!TeleportBeside(guard)) pickupCollider.enabled = true;
    }

    // a carrier takes it along and a free surface takes the player there but a guard or a tight spot keeps it
    protected override void Land(RaycastHit hit)
    {
        Carrier carrier = hit.collider.GetComponentInParent<Carrier>();
        if (carrier != null)
        {
            transform.SetParent(carrier.transform, true);
            Sfx.At(Sfx.Bank.stickyLand, transform.position);
            return;
        }

        EnemyHealth guard = hit.collider.GetComponentInParent<EnemyHealth>();
        if (guard == null && TeleportSpot.Find(hit, playerBody.radius, playerBody.height, solidMask, out Vector3 center))
        {
            TeleportTo(center);
            return;
        }

        // ride along on a guard until he goes down and otherwise stay put
        if (guard != null)
        {
            transform.SetParent(guard.transform, true);
            ridingGuard = guard;
        }
        Stick();
    }

    // the carrier tips it out at a stop so the player lands there or it stays if the spot is too tight
    public void Release(Vector3 floorPoint)
    {
        transform.SetParent(null, true);
        transform.position = floorPoint;
        if (!TryLandOn(floorPoint)) Stick();
    }

    // stays where it is as a pickup with a red outline until it is taken back or too much time passes
    private void Stick()
    {
        pickupCollider.enabled = true;
        SetOutline(stuckColor);
        Sfx.At(Sfx.Bank.stickyLand, transform.position);
        Destroy(gameObject, settings.stuckGadgetDespawnSeconds);
    }

    // tries the spots on both sides of a fallen guard then past his head and feet and says if one worked
    private bool TeleportBeside(EnemyHealth guard)
    {
        Vector3 middle = guard.BodyPosition;
        Vector3[] sides = { guard.transform.right, -guard.transform.right, guard.transform.forward, -guard.transform.forward };
        foreach (Vector3 side in sides)
        {
            Vector3 probe = middle + side * BesideBody + Vector3.up;
            if (Physics.Raycast(probe, Vector3.down, out RaycastHit floor, FloorSearch, solidMask, QueryTriggerInteraction.Ignore) && TryLandOn(floor.point)) return true;
        }
        return false;
    }

    // puts the player standing on the floor at a point if the capsule fits there
    private bool TryLandOn(Vector3 floorPoint)
    {
        Vector3 center = floorPoint + Vector3.up * (playerBody.height / 2f + FloorGap);
        if (!TeleportSpot.FitsAt(center, playerBody.radius, playerBody.height, solidMask)) return false;
        TeleportTo(center);
        return true;
    }

    // moves the player so the capsule is centered on the point and the orb is used up
    private void TeleportTo(Vector3 center)
    {
        player.TeleportTo(center - Vector3.up * (playerBody.height / 2f));
        Sfx.Flat(Sfx.Bank.teleportWhoosh);
        Destroy(gameObject);
    }

    // paints the outline of this orb only
    private void SetOutline(Color color)
    {
        outlineColor.SetColor("_Color", color);
        outline.SetPropertyBlock(outlineColor);
    }
}