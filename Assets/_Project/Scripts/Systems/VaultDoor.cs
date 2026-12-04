using UnityEngine;

// the round vault door whose time lock only opens for a while after the great bell tolls and that stays open once e opens it
public class VaultDoor : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private Bell bell; // the bell whose toll opens the time lock
    [SerializeField] private Transform door; // the round door that turns on its hinge
    [SerializeField] private Transform wheel; // the wheel on the door that spins before it moves
    [SerializeField] private float unlockTime = 15f; // s the time lock stays open after each toll
    [SerializeField] private float wheelTime = 1.2f; // s the wheel spins before the door moves
    [SerializeField] private float wheelTurns = 1.5f; // full turns of the wheel
    [SerializeField] private float openAngle = 110f; // degrees the door swings and negative swings it the other way
    [SerializeField] private float openTime = 2.5f; // s the door takes to swing open
    [SerializeField] private AudioClip wheelSound; // the wheel spinning
    [SerializeField] private AudioClip openSound; // the heavy door swinging
    [SerializeField] private string lockedText = "Locked until the great bell tolls"; // prompt while the time lock is shut
    [SerializeField] private string openText = "Open the vault ({0} s)"; // prompt while the time lock is open and the braces get the seconds left
    [SerializeField] private CameraPan lockedPan; // camera move the first time e is pressed while locked or empty for none
    [SerializeField, TextArea] private string lockedNote; // objective note after the locked pan

    private Quaternion doorShut; // the door as it was placed
    private Quaternion wheelRest; // the wheel as it was placed
    private float openClock = -1f; // s since e opened it or below 0 while it is shut
    private bool wasOpen; // true when it was open at the last checkpoint
    private bool lockedPanPlayed; // the locked pan only plays once

    // true from the moment e opens it
    public bool IsOpen => openClock >= 0f;

    // true while the time lock is open after a toll
    public bool IsUnlocked => UnlockedLeft > 0f;

    // the prompt while it is shut with the seconds left when the time lock is open
    public string Prompt => IsUnlocked ? string.Format(openText, Mathf.CeilToInt(UnlockedLeft)) : lockedText;

    // s the time lock stays open for or 0 while it is shut
    private float UnlockedLeft => Mathf.Max(0f, bell.LastTollTime + unlockTime - Time.time);

    // remember how the door and wheel were placed
    private void Awake()
    {
        doorShut = door.localRotation;
        wheelRest = wheel.localRotation;
    }

    // spins the wheel and then swings the door while the time lock is open
    public void Open()
    {
        if (IsOpen || !IsUnlocked) return;
        openClock = 0f;
        Sfx.At(wheelSound, wheel.position);
    }

    // e on the locked door shows the bell the first time
    public void TryLocked()
    {
        if (lockedPan == null || lockedPanPlayed) return;
        lockedPanPlayed = true;
        lockedPan.Play(lockedNote, false);
    }

    // plays the opening until the door is all the way open
    private void Update()
    {
        if (!IsOpen || openClock >= wheelTime + openTime) return;
        float before = openClock;
        openClock += Time.deltaTime;
        if (before < wheelTime && openClock >= wheelTime) Sfx.At(openSound, door.position);
        Pose(openClock);
    }

    // spins the wheel and then swings the door for how long it has been opening
    private void Pose(float clock)
    {
        float spin = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(clock / wheelTime));
        wheel.localRotation = wheelRest * Quaternion.Euler(0f, 0f, 360f * wheelTurns * spin);
        float swing = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((clock - wheelTime) / openTime));
        door.localRotation = doorShut * Quaternion.Euler(0f, openAngle * swing, 0f);
    }

    // remember if it was open at the checkpoint
    public void SaveState()
    {
        wasOpen = IsOpen;
    }

    // snap open or shut the way it was at the checkpoint
    public void RestoreState()
    {
        openClock = wasOpen ? wheelTime + openTime : -1f;
        Pose(Mathf.Max(openClock, 0f));
    }

    // if it was open at the checkpoint and if the locked pan played for the continue save
    public string SaveText()
    {
        return StateText.Join(wasOpen, lockedPanPlayed);
    }

    // reads both from the continue save
    public void LoadText(string text)
    {
        StateText values = new StateText(text);
        wasOpen = values.Bool();
        lockedPanPlayed = values.Bool();
    }
}