using UnityEngine;

// a short cutscene that freezes the game flies the camera through its child points to look at a target then snaps back and shows a note
public class CameraPan : MonoBehaviour
{
    [SerializeField] private Transform target; // what the camera turns to look at
    [SerializeField] private float lookHeight = 1.5f; // m above the target pivot the camera aims at
    [SerializeField] private float moveTime = 2.5f; // real s to fly from the player to the last point
    [SerializeField] private float holdTime = 1f; // real s on the target before snapping back

    private const float MaxStep = 0.05f; // real s one frame can move the pan so a loading hitch slows it instead of skipping it

    private Transform view; // the player camera
    private Camera viewCamera;
    private Vector3[] path; // the player eye then every child point in order
    private Quaternion startRotation; // where the player was looking
    private Vector3 homePosition; // camera spot under the player to snap back to
    private Quaternion homeRotation;
    private int startMask; // layers the camera drew before the pan
    private bool inputWasOn; // the player scripts were on when the pan started
    private string noteAfter; // note shown once the camera is back
    private bool isTutorial; // true for a tutorial tip and false for an objective
    private float clock = -1f; // real s since the pan started or below 0 while idle

    // true while a pan has the camera
    public static bool IsPlaying { get; private set; }

    // flies the camera then shows the note or only shows the note when the pan can't play
    public void Play(string note, bool tutorial)
    {
        noteAfter = note;
        isTutorial = tutorial;
        bool targetGone = target == null || !target.gameObject.activeInHierarchy;
        if (IsPlaying || targetGone || (tutorial && GameOptions.TutorialOff))
        {
            ShowNote();
            return;
        }

        view = Camera.main.transform;
        viewCamera = view.GetComponent<Camera>();
        homePosition = view.localPosition;
        homeRotation = view.localRotation;
        startRotation = view.rotation;

        path = new Vector3[transform.childCount + 1];
        path[0] = view.position;
        for (int i = 0; i < transform.childCount; i++) path[i + 1] = transform.GetChild(i).position;

        // the hands weapons and tablet are on the player layer and stay behind
        startMask = viewCamera.cullingMask;
        viewCamera.cullingMask &= ~LayerMask.GetMask("Player");

        inputWasOn = FindAnyObjectByType<PlayerController>().enabled;
        if (inputWasOn) GameManager.Instance.SetPlayerInput(false);
        TimeScaleManager.Instance.Request(this, 0f);
        IsPlaying = true;
        clock = 0f;
    }

    // moves the camera in real time because the game is frozen
    private void LateUpdate()
    {
        if (clock < 0f) return;
        clock += Mathf.Min(Time.unscaledDeltaTime, MaxStep);

        // ease in and out along the path while turning toward the target
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(clock / moveTime));
        view.position = PointOnPath(t);
        Vector3 look = target.position + Vector3.up * lookHeight - view.position;
        if (look.sqrMagnitude > 0.01f) view.rotation = Quaternion.Slerp(startRotation, Quaternion.LookRotation(look), t);

        if (clock >= moveTime + holdTime) Finish();
    }

    // a smooth curve through every point of the path where 0 is the player and 1 is the last point
    private Vector3 PointOnPath(float t)
    {
        int last = path.Length - 1;
        if (last == 0) return path[0];
        float along = t * last;
        int i = Mathf.Min((int)along, last - 1);
        float u = along - i;
        Vector3 p0 = path[Mathf.Max(i - 1, 0)];
        Vector3 p1 = path[i];
        Vector3 p2 = path[i + 1];
        Vector3 p3 = path[Mathf.Min(i + 2, last)];

        // catmull rom curve so the camera passes through every point without sharp corners
        return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (3f * p1 - p0 - 3f * p2 + p3) * u * u * u);
    }

    // snaps the camera back to the player gives the game back and shows the note
    private void Finish()
    {
        clock = -1f;
        IsPlaying = false;
        view.localPosition = homePosition;
        view.localRotation = homeRotation;
        viewCamera.cullingMask = startMask;
        TimeScaleManager.Instance.Release(this);
        if (inputWasOn) GameManager.Instance.SetPlayerInput(true);
        ShowNote();
    }

    // the note goes on a card and an objective note goes on the plate instead when the tutorial is off
    private void ShowNote()
    {
        if (string.IsNullOrEmpty(noteAfter)) return;
        HUD hud = FindAnyObjectByType<HUD>();
        if (!isTutorial && GameOptions.TutorialOff) hud.ShowHint(noteAfter);
        else hud.ShowNote(noteAfter);
    }

    // a scene change in the middle of a pan never leaves the flag on
    private void OnDestroy()
    {
        if (clock >= 0f) IsPlaying = false;
    }
}