using UnityEngine;

// the thing a floor is about like the vault keycard that e takes and that can go on the shoulder like the giant roll
public class ObjectivePickup : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private string displayName = "vault keycard"; // name in the prompt
    [SerializeField, TextArea] private string takenHint; // tip shown once it is taken
    [SerializeField] private CameraPan pan; // camera move that shows where to go next or empty for none
    [SerializeField] private GameObject carriedModel; // model on the shoulder once it is taken that slows the player like a body or empty for one that goes in a pocket
    [SerializeField] private AudioClip pickupSound; // played instead of the usual pickup sound or empty
    [SerializeField] private AudioClip stingSound; // played instead of the usual objective sting or empty

    private bool wasTaken; // true when it was already taken at the last checkpoint

    // true once the player has it
    public bool IsTaken { get; private set; }

    // name in the prompt
    public string DisplayName => displayName;

    // a carried objective starts off the shoulder
    private void Awake()
    {
        if (carriedModel != null) carriedModel.SetActive(false);
    }

    // gives it to the player with the pickup sound and the objective sting
    public void Take()
    {
        IsTaken = true;
        gameObject.SetActive(false);
        ShowCarried();
        Sfx.Flat(pickupSound != null ? pickupSound : Sfx.Bank.objectivePickup);
        Sfx.Flat(stingSound != null ? stingSound : Sfx.Bank.objectiveSting, Sfx.Bank.objectiveStingVolume);
        if (pan != null) pan.Play(takenHint, false);
        else if (takenHint != "") FindAnyObjectByType<HUD>().ShowHint(takenHint);
    }

    // remember if it was taken at the checkpoint
    public void SaveState()
    {
        wasTaken = IsTaken;
    }

    // put it back on the desk if it was still there at the checkpoint
    public void RestoreState()
    {
        IsTaken = wasTaken;
        gameObject.SetActive(!IsTaken);
        ShowCarried();
    }

    // puts it on the shoulder while it is taken so the player carries it like a body
    private void ShowCarried()
    {
        if (carriedModel == null) return;
        carriedModel.SetActive(IsTaken);
        if (IsTaken) FindAnyObjectByType<PlayerController>().IsCarrying = true;
    }

    // if it was taken at the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join(wasTaken);
    }

    // reads from the continue save if it was taken at the checkpoint
    public void LoadText(string text)
    {
        wasTaken = new StateText(text).Bool();
    }
}