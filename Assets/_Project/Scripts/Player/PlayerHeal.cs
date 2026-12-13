using UnityEngine;

// h drinks a health tonic from the bag which takes a moment and keeps the weapon busy
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerInventory))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerHeal : MonoBehaviour
{
    [SerializeField] private GameSettings settings;

    private PlayerController player;
    private PlayerInventory inventory;
    private PlayerHealth health;
    private PlayerControls controls;
    private float drinkEndTime = -1f; // game time the tonic is finished or below 0 while not drinking

    // true while a tonic is being drunk so the weapon waits
    public bool IsDrinking => drinkEndTime >= 0f;

    // grab the other player parts
    private void Awake()
    {
        player = GetComponent<PlayerController>();
        inventory = GetComponent<PlayerInventory>();
        health = GetComponent<PlayerHealth>();
    }

    // input is created in the player controller awake so it is read here
    private void Start()
    {
        controls = player.Controls;
    }

    // finishes a drink and starts one when h is pressed with a tonic in the bag and health missing
    private void Update()
    {
        if (IsDrinking && Time.time >= drinkEndTime)
        {
            drinkEndTime = -1f;
            health.Heal(settings.tonicHeal);
        }
        if (IsDrinking || !controls.Player.Heal.WasPressedThisFrame()) return;

        // nothing to drink or nothing to heal only gets the denied click
        if (health.IsFull || !inventory.TryUseTonic())
        {
            Sfx.Ui(Sfx.Bank.shopDenied);
            return;
        }
        drinkEndTime = Time.time + settings.drinkTime;
        Sfx.Flat(Sfx.Bank.tonicDrink);
    }
}