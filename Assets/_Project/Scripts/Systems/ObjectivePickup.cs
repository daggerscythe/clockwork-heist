using UnityEngine;

// the thing a floor is about like the vault keycard that e takes and that can go on the shoulder and be put down again like the giant roll
public class ObjectivePickup : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private string displayName = "vault keycard"; // name in the prompt
    [SerializeField, TextArea] private string takenHint; // tip shown once it is taken
    [SerializeField] private CameraPan pan; // camera move that shows where to go next or empty for none
    [SerializeField] private GameObject carriedModel; // model on the shoulder once it is taken that slows the player like a body or empty for one that goes in a pocket
    [SerializeField] private AudioClip pickupSound; // played instead of the usual pickup sound or empty
    [SerializeField] private AudioClip stingSound; // played instead of the usual objective sting or empty
    [SerializeField] private GameObject openedPart; // part that stays gone once it is first taken like the glass of the case or empty

    private BoxCollider box; // what e finds which fits the case at first and the objective itself once put down
    private Vector3 startCenter; // the box as placed
    private Vector3 startSize;
    private bool wasTaken; // true when the player had it at the last checkpoint
    private bool wasEverTaken; // true when it had been taken at least once by the last checkpoint
    private Vector3 savedPosition; // where it was at the last checkpoint

    // the carried objective on the player's shoulder or null
    public static ObjectivePickup Carried { get; private set; }

    // true while the player has it
    public bool IsTaken { get; private set; }

    // true once it has been taken even if it was put down again since
    public bool EverTaken { get; private set; }

    // name in the prompt
    public string DisplayName => displayName;

    // true for one carried on the shoulder like the giant roll which needs both hands
    public bool GoesOnShoulder => carriedModel != null;

    // a carried objective starts off the shoulder and the box and spot are remembered
    private void Awake()
    {
        if (carriedModel != null) carriedModel.SetActive(false);
        box = GetComponent<BoxCollider>();
        if (box != null)
        {
            startCenter = box.center;
            startSize = box.size;
        }
        savedPosition = transform.position;
    }

    // a scene change never leaves an old objective on the shoulder
    private void OnDestroy()
    {
        if (Carried == this) Carried = null;
    }

    // gives it to the player with the pickup sound the objective sting and the pan the first time and quietly after that
    public void Take()
    {
        bool first = !EverTaken;
        IsTaken = true;
        EverTaken = true;
        gameObject.SetActive(false);
        if (openedPart != null) openedPart.SetActive(false);
        ShowCarried();

        // picking a carried objective up again is only the lift sound
        if (!first)
        {
            Sfx.Flat(Sfx.Bank.bodyPickUp);
            return;
        }

        Sfx.Flat(pickupSound != null ? pickupSound : Sfx.Bank.objectivePickup);
        Sfx.Flat(stingSound != null ? stingSound : Sfx.Bank.objectiveSting, Sfx.Bank.objectiveStingVolume);
        if (pan != null) pan.Play(takenHint, false);
        else if (takenHint != "") FindAnyObjectByType<HUD>().ShowHint(takenHint);
    }

    // a carried objective goes down standing on the floor at a point and waits to be picked up again
    public void PutDown(Vector3 floorPoint)
    {
        IsTaken = false;
        gameObject.SetActive(true);
        Bounds shown = ShownBounds();
        transform.position += floorPoint - new Vector3(shown.center.x, shown.min.y, shown.center.z);
        FitBox();
        ShowCarried();
        Sfx.At(Sfx.Bank.bodyDrop, floorPoint);
    }

    // remember if the player had it if it was ever taken and where it was at the checkpoint
    public void SaveState()
    {
        wasTaken = IsTaken;
        wasEverTaken = EverTaken;
        savedPosition = transform.position;
    }

    // put it back where it was at the checkpoint on the shoulder on the floor or still in its case
    public void RestoreState()
    {
        IsTaken = wasTaken;
        EverTaken = wasEverTaken;
        transform.position = savedPosition;
        gameObject.SetActive(!IsTaken);
        if (openedPart != null) openedPart.SetActive(!EverTaken);
        FitBox();
        ShowCarried();
    }

    // the e box fits the case until it is first taken and the objective itself after that
    // the world box is used as the local one so the object must stay unturned and unscaled
    private void FitBox()
    {
        if (box == null || !gameObject.activeInHierarchy) return;
        if (!EverTaken)
        {
            box.center = startCenter;
            box.size = startSize;
            return;
        }
        Bounds shown = ShownBounds();
        box.center = transform.InverseTransformPoint(shown.center);
        box.size = shown.size;
    }

    // the box around every part that shows
    private Bounds ShownBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(transform.position, Vector3.zero);
        Bounds shown = renderers[0].bounds;
        foreach (Renderer r in renderers) shown.Encapsulate(r.bounds);
        return shown;
    }

    // puts it on the shoulder while it is taken so the player carries it like a body
    private void ShowCarried()
    {
        if (carriedModel == null) return;
        carriedModel.SetActive(IsTaken);
        FindAnyObjectByType<PlayerController>().IsCarrying = IsTaken;
        if (IsTaken) Carried = this;
        else if (Carried == this) Carried = null;
    }

    // the state at the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join(wasTaken, wasEverTaken, savedPosition);
    }

    // reads the state at the checkpoint from the continue save
    public void LoadText(string text)
    {
        StateText values = new StateText(text);
        wasTaken = values.Bool();
        wasEverTaken = values.Bool();
        savedPosition = values.Vector();
    }
}