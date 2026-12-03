using UnityEngine;
using UnityEngine.SceneManagement;

// the way out of a floor that clears it when the player walks in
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

    private float loadTime = -1f; // real time the next scene loads or below 0 until the player arrives

    // the player walking in takes the controls away and starts the wait
    private void OnTriggerEnter(Collider other)
    {
        if (loadTime >= 0f || !other.CompareTag("Player") || GameManager.Instance.IsOver) return;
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