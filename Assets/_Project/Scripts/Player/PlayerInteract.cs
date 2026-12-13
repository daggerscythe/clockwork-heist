using UnityEngine;

// e picks up drops and hides bodies takes coins gadgets and tonics opens doors the shop and the vault hacks cameras and held behind a guard pickpockets
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerInventory))]
public class PlayerInteract : MonoBehaviour
{
    [SerializeField] private GameSettings settings;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private GameObject carriedGuard; // guard model shown on the shoulder while carrying
    [SerializeField] private GameObject carriedWhistleblower; // red cap model shown instead while carrying a whistleblower
    [SerializeField] private HackMinigame hackMinigame;

    private const float DropDistance = 0.8f; // m in front of the player a body is put down
    private const float WaistHeight = 0.5f; // m up from the feet where the drop checks for walls
    private const float FloorSearch = 3f; // m down to look for floor under a dropped body
    private const float TapTime = 0.2f; // s of holding e on a body before the rustle and the bar start
    private const float BodyMiddle = 1f; // m up from the feet where the player counts as standing in an exit
    private const float PutDownDistance = 1.5f; // m in front of the player a carried objective like the giant roll is put down
    private const float PickupAim = 0.1f; // m of slack around the crosshair when looking for a pickup lying on a prop

    private PlayerController player;
    private PlayerInventory inventory;
    private PlayerHealth health;
    private PlayerControls controls;
    private int lookMask; // things the player can look at or that block the view
    private int pickupMask; // only pickups coins tonics and objectives
    private int pickupLayer; // the layer pickups sit on
    private EnemyHealth carried; // body on the shoulder or null
    private float holdTime; // s e has been held for a pickpocket or on a body
    private float holdLength = 1f; // s the current hold takes to fill
    private float holdDelay; // s into the hold before the bar shows so a tap never flashes it
    private EnemyHealth heldBody; // body e was pressed on and is still held on or null
    private AudioSource rustle; // pickpocket rustle playing during a hold on a body

    // what e does right now for the hud and empty when nothing
    public string Prompt { get; private set; } = "";

    // true when the prompt is something e does so the hud shows the key
    public bool PromptHasKey { get; private set; }

    // 0 to 1 of the pickpocket hold or the hold to lift a body
    public float HoldFraction => holdTime <= holdDelay ? 0f : (holdTime - holdDelay) / (holdLength - holdDelay);

    // grab components and build the mask
    private void Awake()
    {
        player = GetComponent<PlayerController>();
        inventory = GetComponent<PlayerInventory>();
        health = GetComponent<PlayerHealth>();
        lookMask = ~LayerMask.GetMask("Player", "ShadowVolume", "Ignore Raycast");
        pickupLayer = LayerMask.NameToLayer("Interactable");
        pickupMask = 1 << pickupLayer;
        ShowCarried(null);
    }

    // input is created in the player controller awake so it is read here
    private void Start()
    {
        controls = player.Controls;
    }

    // empties the shoulder without dropping so a checkpoint restore can put the guard back
    public void ForgetCarried()
    {
        EmptyShoulder();
        holdTime = 0f;
    }

    // works out what e would do on whatever the player is looking at
    private void Update()
    {
        bool looking = LookAt(out RaycastHit hit);
        Collider target = looking && hit.distance <= settings.interactRange ? hit.collider : null;
        SecurityCamera aimedCamera = looking ? hit.collider.GetComponentInParent<SecurityCamera>() : null;
        bool pressed = controls.Player.Interact.WasPressedThisFrame();

        // a pickup sunk into the prop it lies on like a bench seat still counts when that prop is all that is in the way
        Collider item = target != null && target.gameObject.layer != pickupLayer ? PickupOn(target) : target;

        // looking away from a body ends the hold on it
        if (heldBody != null && (target == null || target.GetComponentInParent<EnemyHealth>() != heldBody)) EndBodyHold();

        // with a body on the shoulder e hides it in a stash being looked at
        BodyStash stash = carried != null && target != null ? target.GetComponentInParent<BodyStash>() : null;
        if (stash != null)
        {
            holdTime = 0f;
            ShowPrompt("Hide body", true);
            if (pressed) HideCarried(stash);
            return;
        }

        // standing at an exit that waits for e like the shop ladder measured from the middle of the body
        LevelExit exit = LevelExit.Around(transform.position + Vector3.up * BodyMiddle);
        if (exit != null)
        {
            holdTime = 0f;
            ShowPrompt(exit.Prompt, true);
            if (pressed) exit.Leave();
            return;
        }

        // a camera in hack range can be hacked with a kit while standing on the ground with no body on the shoulder
        if (aimedCamera != null && carried == null)
        {
            holdTime = 0f;
            string blocked = WhyCantHack(aimedCamera);
            ShowPrompt(blocked ?? "Hack camera", blocked == null);
            if (pressed && blocked == null && player.IsGrounded) hackMinigame.Begin(aimedCamera);
            return;
        }

        // gadgets lying around including a stuck sticky teleport
        GadgetPickup pickup = item != null ? item.GetComponent<GadgetPickup>() : null;
        if (pickup != null)
        {
            holdTime = 0f;
            ShowPrompt("Take " + AbilityWheel.NameOf(pickup.Gadget), true);
            if (pressed) pickup.Take(inventory);
            return;
        }

        // a health tonic is drunk on the spot and waits while health is full
        HealthPickup tonic = item != null ? item.GetComponent<HealthPickup>() : null;
        if (tonic != null)
        {
            holdTime = 0f;
            ShowPrompt(health.IsFull ? "Health full" : "Drink Health Tonic", !health.IsFull);
            if (pressed && !health.IsFull) tonic.Drink(health);
            return;
        }

        // the floor objective like the vault keycard and one that goes on the shoulder needs the body put down first
        ObjectivePickup objective = item != null ? item.GetComponent<ObjectivePickup>() : null;
        if (objective != null)
        {
            holdTime = 0f;
            bool handsFull = carried != null && objective.GoesOnShoulder;
            ShowPrompt(handsFull ? "Hands full" : "Take the " + objective.DisplayName, !handsFull);
            if (pressed && !handsFull) objective.Take();
            return;
        }

        // the black market counter opens the shop
        ShopCounter counter = target != null ? target.GetComponentInParent<ShopCounter>() : null;
        if (counter != null)
        {
            holdTime = 0f;
            ShowPrompt(counter.Prompt, true);
            if (pressed) counter.Open();
            return;
        }

        // the vault door opens with e only while its time lock is open and then stays open
        VaultDoor vault = target != null ? target.GetComponentInParent<VaultDoor>() : null;
        if (vault != null && !vault.IsOpen)
        {
            holdTime = 0f;
            ShowPrompt(vault.Prompt, vault.IsUnlocked);
            if (pressed && vault.IsUnlocked) vault.Open();
            else if (pressed) vault.TryLocked();
            return;
        }

        // a door opens or closes unless it waits for an objective the player doesn't have yet
        Door door = target != null ? target.GetComponentInParent<Door>() : null;
        if (door != null)
        {
            // an open door always closes and a shut one opens unless it waits for an objective
            holdTime = 0f;
            string locked = door.IsOpen ? null : door.LockedReasonFor(transform.position);
            ShowPrompt(locked ?? (door.IsOpen ? "Close door" : "Open door"), locked == null);
            if (pressed && locked == null) door.Toggle();
            else if (pressed) door.TryLocked();
            return;
        }

        EnemyHealth guard = target != null ? target.GetComponentInParent<EnemyHealth>() : null;
        Loot loot = target != null ? target.GetComponentInParent<Loot>() : null;

        // a knocked out or dead guard is looted with a tap and lifted by holding
        if (guard != null && guard.IsDown)
        {
            bool hasLoot = loot != null && loot.HasCoins;

            // with the hands full like with the giant roll a body can only be looted
            if (!player.IsCarrying)
            {
                ShowPrompt(hasLoot ? "Loot   Hold to pick up" : "Hold to pick up", true);
                HoldBody(guard, loot, pressed);
                return;
            }
            if (hasLoot)
            {
                ShowPrompt("Loot", true);
                if (pressed) TakeCoins(loot);
                return;
            }

            // with nothing else to use e drops the body on the shoulder in front
            if (carried != null)
            {
                ShowPrompt("Drop body", true);
                if (pressed) DropCarried();
                return;
            }
        }

        // an unaware guard with coins can be pickpocketed from behind
        if (guard != null && loot != null && loot.HasCoins && guard.IsUnaware(cameraTransform.position))
        {
            holdLength = settings.pickpocketHoldTime;
            holdDelay = 0f;
            ShowPrompt("Hold to pickpocket", true);
            HoldPickpocket(loot);
            return;
        }

        holdTime = 0f;

        // a coin pile in the level
        Loot pile = item != null ? item.GetComponentInParent<Loot>() : null;
        if (guard == null && pile != null && pile.HasCoins)
        {
            ShowPrompt("Take coins", true);
            if (pressed) TakeCoins(pile);
            return;
        }

        // with nothing else to use e puts a carried objective like the giant roll down in front
        if (ObjectivePickup.Carried != null)
        {
            ShowPrompt("Put down the " + ObjectivePickup.Carried.DisplayName, true);
            if (pressed) ObjectivePickup.Carried.PutDown(FloorInFront(PutDownDistance));
            return;
        }

        ShowPrompt("", false);
    }

    // sets the prompt text and whether the hud shows the e key with it
    private void ShowPrompt(string text, bool hasKey)
    {
        Prompt = text;
        PromptHasKey = hasKey;
    }

    // takes every coin from loot with a jingle when there were any
    private void TakeCoins(Loot loot)
    {
        int coins = loot.TakeAll();
        if (coins == 0) return;
        inventory.AddCoins(coins);
        Sfx.Flat(Sfx.Bank.lootCoins);
    }

    // m a camera can be hacked from after the hack range upgrade
    private float HackRange => settings.hackRange + RunState.UpgradeLevel(Upgrade.HackRange) * settings.hackRangeUpgrade;

    // a pickup within reach under the crosshair that rests on or in the prop the look hit or null
    private Collider PickupOn(Collider prop)
    {
        Ray look = new Ray(cameraTransform.position, cameraTransform.forward);
        if (!Physics.SphereCast(look, PickupAim, out RaycastHit hit, settings.interactRange, pickupMask, QueryTriggerInteraction.Ignore)) return null;
        return hit.collider.bounds.Intersects(prop.bounds) ? hit.collider : null;
    }

    // the first thing in front of the player as far as the hack range reaches
    private bool LookAt(out RaycastHit hit)
    {
        float reach = Mathf.Max(settings.interactRange, HackRange);
        return Physics.Raycast(cameraTransform.position, cameraTransform.forward, out hit, reach, lookMask, QueryTriggerInteraction.Ignore);
    }

    // why a camera can't be hacked right now or null when it can
    private string WhyCantHack(SecurityCamera securityCamera)
    {
        if (securityCamera.IsHacked) return "Camera hacked";
        if (!securityCamera.CanRetry) return "Hack again in " + Mathf.CeilToInt(securityCamera.RetryTime - Time.time) + " s";
        if (!inventory.Has(Ability.HackKit)) return "Need a Hack Kit";
        return null;
    }

    // loots the body then lifts it onto the shoulder
    private void PickUp(EnemyHealth body, Loot loot)
    {
        if (loot != null) TakeCoins(loot);
        carried = body;
        body.PickUp();
        Sfx.Flat(Sfx.Bank.bodyPickUp);
        player.IsCarrying = true;
        ShowCarried(body);
    }

    // shows the shoulder model that matches the body or hides both for null
    private void ShowCarried(EnemyHealth body)
    {
        bool whistleblower = body != null && body.GetComponent<EnemyAI>().IsWhistleblower;
        carriedGuard.SetActive(body != null && !whistleblower);
        carriedWhistleblower.SetActive(whistleblower);
    }

    // a press on a body loots it when let go and holding on lifts it with a rustle while held
    private void HoldBody(EnemyHealth body, Loot loot, bool pressed)
    {
        if (pressed)
        {
            heldBody = body;
            holdTime = 0f;
            holdLength = settings.bodyHoldTime;
            holdDelay = TapTime;
        }

        // the hold only counts when e went down on this body
        if (heldBody != body) return;

        // letting go before the body is lifted only loots it
        if (!controls.Player.Interact.IsPressed())
        {
            EndBodyHold();
            if (loot != null) TakeCoins(loot);
            return;
        }

        holdTime += Time.deltaTime;
        if (holdTime >= TapTime && rustle == null) rustle = Sfx.Flat(Sfx.Bank.pickpocketRustle);
        if (holdTime < holdLength) return;
        EndBodyHold();
        PickUp(body, loot);
    }

    // stops a hold on a body and its rustle
    private void EndBodyHold()
    {
        if (rustle != null) rustle.Stop();
        rustle = null;
        heldBody = null;
        holdTime = 0f;
    }

    // holding e fills up and then takes the coins and letting go starts over
    private void HoldPickpocket(Loot loot)
    {
        if (!controls.Player.Interact.IsPressed())
        {
            holdTime = 0f;
            return;
        }

        if (holdTime == 0f) Sfx.Flat(Sfx.Bank.pickpocketRustle); // rustle once as the hold starts
        holdTime += Time.deltaTime;
        if (holdTime < settings.pickpocketHoldTime) return;
        TakeCoins(loot);
        holdTime = 0f;
    }

    // hides the body on the shoulder in a stash without a sound guards can hear
    private void HideCarried(BodyStash stash)
    {
        carried.Hide(stash.ExitPoint.position, stash.ExitPoint.rotation);
        Sfx.At(Sfx.Bank.bodyStash, stash.transform.position);
        EmptyShoulder();
    }

    // puts the body on the floor in front and makes a thud guards can hear
    private void DropCarried()
    {
        Vector3 spot = FloorInFront(DropDistance);
        carried.Drop(spot, Quaternion.LookRotation(transform.right));
        Sfx.At(Sfx.Bank.bodyDrop, spot);
        EmptyShoulder();
    }

    // nothing on the shoulder any more
    private void EmptyShoulder()
    {
        carried = null;
        player.IsCarrying = false;
        ShowCarried(null);
    }

    // the floor a distance in front of the player or at their feet when a wall is in the way
    private Vector3 FloorInFront(float distance)
    {
        Vector3 waist = transform.position + Vector3.up * WaistHeight;
        Vector3 spot = transform.position + transform.forward * distance;

        // at the feet if a wall is in the way
        if (Physics.Raycast(waist, transform.forward, distance, lookMask, QueryTriggerInteraction.Ignore))
            spot = transform.position;

        // find the floor so nothing put down ever floats
        if (Physics.Raycast(spot + Vector3.up, Vector3.down, out RaycastHit floor, FloorSearch, lookMask, QueryTriggerInteraction.Ignore))
            spot = floor.point;
        return spot;
    }
}