using TMPro;
using UnityEngine;
using UnityEngine.UI;

// shows the player info on screen
public class HUD : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerInteract interact;
    [SerializeField] private AbilityWheel wheel;
    [SerializeField] private TeleportAbility teleport;
    [SerializeField] private Image healthFill;
    [SerializeField] private Image tonicIcon; // health tonic left of the health bar
    [SerializeField] private TMP_Text tonicText; // how many tonics are in the bag
    [SerializeField] private Color noTonicColor = new Color(1f, 1f, 1f, 0.35f); // faded icon while the bag is empty
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private GameObject promptPlate; // smoked glass behind the prompt
    [SerializeField] private GameObject promptKey; // e key cap shown when the prompt is something e does
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private Image abilityIcon;
    [SerializeField] private TMP_Text abilityText;
    [SerializeField] private Image cooldownPie; // grey pie over the picked ability icon while teleport recharges
    [SerializeField] private Image wheelCooldownPie; // the same pie over the teleport icon on the wheel
    [SerializeField] private GameObject holdBar;
    [SerializeField] private Image holdFill;
    [SerializeField] private GameObject crosshair; // dot in the middle of the screen
    [SerializeField] private GameObject crosshairRing; // ring around the dot while e can be used
    [SerializeField] private TMP_Text hintText; // tip from a hint trigger the keycard or the exit
    [SerializeField] private float hintTime = 8f; // real s a tip stays up
    [SerializeField, TextArea] private string menuNote = "You can access all notes in the menu (Esc)."; // shown once after the first note
    [SerializeField] private NotePopup notePopup; // card that stops the game for a tutorial note
    [SerializeField] private string cancelFormat = "(Left Click) Cancel {0}"; // prompt while aiming anything left click cancels and the braces get its name

    private const string CountColor = "#F0C478"; // amber for gadget counts
    private static bool menuNoteDone; // the menu note shows once each time the game starts
    private float hintEndTime; // real time the tip clears
    private string waitingNote = ""; // note that shows once the plate is free
    private GadgetThrower thrower; // aims the sticky teleport and decoy
    private SleepDart dart; // aims the sleep dart

    // the crosshair is on by default and other scripts can hide it for menus or cutscenes
    public bool CrosshairVisible { get; set; } = true;

    // the throw and dart aiming live on the player next to teleport
    private void Awake()
    {
        thrower = teleport.GetComponent<GadgetThrower>();
        dart = teleport.GetComponent<SleepDart>();
    }

    // shows a tip that clears itself after the hint time and replaces any tip already up
    public void ShowHint(string text)
    {
        hintText.text = text;
        hintEndTime = Time.unscaledTime + hintTime;
    }

    // a tutorial tip kept for the notes menu and shown on a card that stops the game unless the tutorial is off
    public void ShowNote(string text)
    {
        Notes.Add(text);
        if (GameOptions.TutorialOff) return;
        notePopup.Show(text);

        // the first note of the run is followed by the one about the notes menu
        if (menuNoteDone) return;
        menuNoteDone = true;
        waitingNote = menuNote;
    }

    // an objective note kept for the notes menu that goes on the plate instead of a card while the tutorial is off
    public void ShowObjective(string text)
    {
        if (!GameOptions.TutorialOff)
        {
            ShowNote(text);
            return;
        }
        Notes.Add(text);
        ShowHint(text);
    }

    // keep everything matching the player
    private void Update()
    {
        // shrink the fill from the right so the sliced edges stay clean
        healthFill.rectTransform.anchorMax = new Vector2(playerHealth.HealthFraction, 1f);

        coinsText.text = inventory.Coins.ToString();

        // the tonics h can drink and a faded icon when there are none
        tonicText.text = "\u00D7" + inventory.Tonics;
        tonicIcon.color = inventory.Tonics > 0 ? Color.white : noTonicColor;

        // while aiming anything the prompt says how to cancel it in place of what e does
        bool aiming = teleport.IsAiming || thrower.IsAiming || dart.IsAiming;
        string prompt = aiming ? string.Format(cancelFormat, AbilityWheel.NameOf(wheel.Selected)) : interact.Prompt;
        bool promptHasKey = !aiming && interact.PromptHasKey;

        // the prompt hides with the crosshair so menus and the hack screen stay clean
        bool showPrompt = CrosshairVisible && prompt != "";
        promptPlate.SetActive(showPrompt);
        promptKey.SetActive(promptHasKey);
        promptText.text = prompt;

        // what right click uses and how many are left
        Ability picked = wheel.Selected;
        abilityIcon.sprite = wheel.IconOf(picked);
        abilityText.text = picked == Ability.Teleport
            ? AbilityWheel.NameOf(picked)
            : AbilityWheel.NameOf(picked) + "  <color=" + CountColor + ">\u00D7" + inventory.CountText(picked) + "</color>";
        
        // both pies empty as teleport recharges and the hud one only covers the teleport icon
        float cooldown = teleport.CooldownLeft;
        cooldownPie.fillAmount = picked == Ability.Teleport ? cooldown : 0f;
        wheelCooldownPie.fillAmount = cooldown;
        
        // the hold bar only shows while pickpocketing
        holdBar.SetActive(interact.HoldFraction > 0f);
        holdFill.rectTransform.anchorMax = new Vector2(interact.HoldFraction, 1f);

        // a tip clears itself in real time so slow motion doesn't hold it up
        if (hintText.text != "" && Time.unscaledTime >= hintEndTime) hintText.text = "";

        // the menu note takes the plate once the note card is closed and the plate is free
        if (hintText.text == "" && waitingNote != "" && !NotePopup.IsOpen)
        {
            Sfx.Ui(Sfx.Bank.noteScribble);
            ShowHint(waitingNote);
            waitingNote = "";
        }

        crosshair.SetActive(CrosshairVisible);
        crosshairRing.SetActive(CrosshairVisible && promptHasKey);
    }
}