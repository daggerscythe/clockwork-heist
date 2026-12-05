using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// the way out of a floor that clears it when the player walks in or presses e inside it
[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    [SerializeField] private string nextScene = "MainMenu"; // scene loaded once the floor is cleared
    [SerializeField] private string floorAfterShop; // on an exit into the shop the floor the shop leads to or empty
    [SerializeField] private bool toNextFloor; // tick on the shop's exit so it loads the floor the last exit picked
    [SerializeField] private bool endsRun; // tick on the last floor's exit so the continue save is cleared
    [SerializeField] private string clearedText = "Floor cleared"; // tip shown while it loads
    [SerializeField] private float loadDelay = 2f; // real s before the next scene loads
    [SerializeField] private ObjectivePickup key; // objective the player needs before the exit lets them out or empty for none
    [SerializeField] private string lockedText = "Locked"; // tip shown while the player doesn't have the key
    [SerializeField] private AudioClip clearedSound; // one shot when the floor clears like the lift gate or empty for none
    [SerializeField] private AudioSource rideSound; // plays while the next floor loads like the lift moving or empty for none
    [SerializeField] private bool needsE; // tick so the player presses e inside the box instead of leaving by walking in
    [SerializeField] private string prompt = "Climb up to the next floor"; // e prompt while the player stands in the box

    private static readonly List<LevelExit> waitingForE = new List<LevelExit>(); // every exit in the scene that needs e
    private Collider box; // the space the player stands in
    private float loadTime = -1f; // real time the next scene loads or below 0 until the player arrives

    // e prompt while the player stands in the box
    public string Prompt => prompt;

    // an exit that waits for e is checked every frame instead of by trigger events
    private void Awake()
    {
        box = GetComponent<Collider>();
        if (needsE) waitingForE.Add(this);
    }

    // a scene change never leaves an old exit in the list
    private void OnDestroy()
    {
        waitingForE.Remove(this);
    }

    // the exit that needs e around a point or null which a teleport out of the box can never get stuck on
    public static LevelExit Around(Vector3 point)
    {
        foreach (LevelExit exit in waitingForE)
        {
            if ((exit.box.ClosestPoint(point) - point).sqrMagnitude < 0.0001f) return exit;
        }
        return null;
    }

    // the player walking in leaves at once unless the exit waits for e
    private void OnTriggerEnter(Collider other)
    {
        if (!needsE && other.CompareTag("Player")) Leave();
    }

    // takes the controls away and starts the wait unless the key is missing
    public void Leave()
    {
        if (loadTime >= 0f || GameManager.Instance.IsOver) return;
        HUD hud = FindAnyObjectByType<HUD>();

        // without the key the exit only says why it won't open
        if (key != null && !key.IsTaken)
        {
            hud.ShowHint(lockedText);
            return;
        }

        loadTime = Time.unscaledTime + loadDelay;
        GameManager.Instance.SetPlayerInput(false);
        hud.ShowHint(clearedText);
        Sfx.Flat(clearedSound);
        if (rideSound != null) rideSound.Play();
        FindAnyObjectByType<PlayerInventory>().CarryToNextFloor();
        if (!string.IsNullOrEmpty(floorAfterShop)) RunState.SetNextFloor(floorAfterShop);
    }

    // loads the next scene once the wait is over and a finished run clears the save
    private void Update()
    {
        if (loadTime < 0f || Time.unscaledTime < loadTime) return;
        if (endsRun) SaveFile.Delete();

        // the shop leads on to the floor the exit before it picked and the next scene is the fallback
        bool fromShop = toNextFloor && !string.IsNullOrEmpty(RunState.NextFloor);
        SceneManager.LoadScene(fromShop ? RunState.NextFloor : nextScene);
    }
}