using UnityEngine;

// a hinged door that e swings open and shut and that can be locked for good or until the player has an objective or from one side
public class Door : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private Transform[] leaves; // parts that turn on their hinge and every second one turns the other way
    [SerializeField] private float openAngle = 95f; // degrees the leaves turn and negative swings them the other way
    [SerializeField] private float openTime = 0.6f; // s to swing fully open
    [SerializeField] private bool alwaysLocked; // locked from both sides for good like the bank's front doors
    [SerializeField] private ObjectivePickup key; // objective that unlocks it from both sides or empty for none
    [SerializeField] private Transform latchSide; // empty in the room the door always opens from or empty for none
    [SerializeField] private string lockedText = "Locked"; // prompt while it is locked from both sides
    [SerializeField] private string otherSideText = "Locked from the other side"; // prompt from the side away from the latch
    [SerializeField] private CameraPan lockedPan; // camera move the first time e is pressed while locked or empty for none
    [SerializeField, TextArea] private string lockedNote; // objective note after the locked pan

    private Quaternion[] closedRotations; // each leaf as it was placed
    private float openAmount; // 0 closed to 1 open
    private bool wasOpen; // true when it was open at the last checkpoint
    private bool lockedPanPlayed; // the locked pan only plays once

    // true while it is open or opening
    public bool IsOpen { get; private set; }

    // the prompt while it can't be opened from where the player stands or null when it can
    public string LockedReasonFor(Vector3 point)
    {
        // a door that never opens is locked from both sides
        if (alwaysLocked) return lockedText;

        // the latch side always opens it and a taken key opens it from anywhere
        if (latchSide != null && Vector3.Dot(point - transform.position, latchSide.position - transform.position) > 0f) return null;
        if (key != null && key.IsTaken) return null;

        // locked from one side says so and a key alone locks it from both sides
        if (latchSide != null) return otherSideText;
        return key != null ? lockedText : null;
    }

    // remember how the leaves were placed
    private void Awake()
    {
        closedRotations = new Quaternion[leaves.Length];
        for (int i = 0; i < leaves.Length; i++) closedRotations[i] = leaves[i].localRotation;
    }

    // e on the locked door shows what opens it the first time
    public void TryLocked()
    {
        if (lockedPan == null || lockedPanPlayed) return;
        lockedPanPlayed = true;
        lockedPan.Play(lockedNote, false);
    }

    // swings it open or shut with a creak
    public void Toggle()
    {
        IsOpen = !IsOpen;
        Sfx.At(Sfx.Bank.doorOpen, transform.position);
    }

    // swings the leaves toward open or shut with an ease in and out
    private void Update()
    {
        float target = IsOpen ? 1f : 0f;
        if (openAmount == target) return;
        openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / openTime);
        Turn(Mathf.SmoothStep(0f, 1f, openAmount));
    }

    // turns every leaf the given part of the way open
    private void Turn(float amount)
    {
        for (int i = 0; i < leaves.Length; i++)
        {
            float angle = (i % 2 == 0 ? openAngle : -openAngle) * amount;
            leaves[i].localRotation = closedRotations[i] * Quaternion.Euler(0f, angle, 0f);
        }
    }

    // remember if it was open at the checkpoint
    public void SaveState()
    {
        wasOpen = IsOpen;
    }

    // snap open or shut the way it was at the checkpoint
    public void RestoreState()
    {
        IsOpen = wasOpen;
        openAmount = IsOpen ? 1f : 0f;
        Turn(openAmount);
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