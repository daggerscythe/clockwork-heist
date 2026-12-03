using UnityEngine;

// a cart that rolls back and forth along its points and at each end stops tips its bin and lets out whatever rode in it
public class Carrier : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private Transform[] points; // path from the first stop to the last in order
    [SerializeField] private Transform[] dropPoints; // floor spots where riders land at the first stop and at the last stop
    [SerializeField] private Transform bin; // the part that tips at the stops
    [SerializeField] private AudioSource rollSound; // rail rumble while the cart moves
    [SerializeField] private float speed = 1.5f; // m/s
    [SerializeField] private float waitTime = 6f; // s at each stop
    [SerializeField] private float tipAngle = 35f; // degrees the bin tips to the right of the path
    [SerializeField] private float tipTime = 0.6f; // s to tip over and again to tip back
    [SerializeField] private float startDistance; // m along the path where the cart is when the floor starts
    [SerializeField] private bool startForward = true; // true rolls toward the last stop first

    private const float AheadDistance = 1.4f; // m from the cart's middle to the space it checks for the player
    private static readonly Vector3 AheadSize = new Vector3(0.7f, 0.8f, 0.4f); // m half size of that space

    private float[] segmentLengths; // m of each stretch between two points
    private float length; // m of the whole path
    private float distance; // m along the path
    private float direction; // 1 toward the last stop and -1 toward the first
    private float waitLeft; // s left at a stop or 0 while rolling
    private bool dropped; // riders were let out at this stop already
    private Quaternion binRest; // the bin upright
    private int playerMask;
    private float savedDistance, savedDirection, savedWaitLeft; // where the cart was at the last checkpoint
    private bool savedDropped;

    // measure the path and put the cart at its start
    private void Awake()
    {
        segmentLengths = new float[points.Length - 1];
        for (int i = 0; i < segmentLengths.Length; i++)
        {
            segmentLengths[i] = Vector3.Distance(points[i].position, points[i + 1].position);
            length += segmentLengths[i];
        }
        binRest = bin.localRotation;
        playerMask = LayerMask.GetMask("Player");
        distance = Mathf.Clamp(startDistance, 0f, length);
        direction = startForward ? 1f : -1f;
        Place();
        rollSound.Play();
    }

    // waits and tips at a stop or rolls on unless the player stands in the way
    private void Update()
    {
        if (waitLeft > 0f)
        {
            Wait();
            return;
        }

        // the cart waits for a player standing in its way instead of shoving them
        if (Physics.CheckBox(transform.position + transform.forward * (direction * AheadDistance) + Vector3.up * AheadSize.y, AheadSize, transform.rotation, playerMask, QueryTriggerInteraction.Ignore))
        {
            rollSound.Pause();
            return;
        }
        if (!rollSound.isPlaying) rollSound.UnPause();

        distance += direction * speed * Time.deltaTime;
        if (distance >= length || distance <= 0f)
        {
            distance = Mathf.Clamp(distance, 0f, length);
            waitLeft = waitTime;
            dropped = false;
            rollSound.Stop();
        }
        Place();
    }

    // tips the bin over then lets the riders out then tips back and sets off the other way
    private void Wait()
    {
        waitLeft -= Time.deltaTime;
        float elapsed = waitTime - waitLeft;
        SetTip(Mathf.Clamp01(Mathf.Min(elapsed, waitLeft) / tipTime));

        if (!dropped && elapsed >= tipTime)
        {
            dropped = true;
            Transform spot = dropPoints[distance <= 0f ? 0 : 1];
            foreach (ICarrierRider rider in GetComponentsInChildren<ICarrierRider>()) rider.Release(spot.position);
        }

        if (waitLeft > 0f) return;
        waitLeft = 0f;
        SetTip(0f);
        direction = -direction;
        rollSound.Play();
    }

    // puts the cart at its distance along the path facing the way the path runs
    private void Place()
    {
        float left = distance;
        for (int i = 0; i < segmentLengths.Length; i++)
        {
            if (left <= segmentLengths[i] || i == segmentLengths.Length - 1)
            {
                Vector3 from = points[i].position;
                Vector3 to = points[i + 1].position;
                float part = segmentLengths[i] > 0f ? Mathf.Clamp01(left / segmentLengths[i]) : 0f;
                transform.SetPositionAndRotation(Vector3.Lerp(from, to, part), Quaternion.LookRotation(to - from));
                return;
            }
            left -= segmentLengths[i];
        }
    }

    // tips the bin a part of the way over from 0 upright to 1 fully tipped
    private void SetTip(float amount)
    {
        bin.localRotation = binRest * Quaternion.Euler(0f, 0f, -tipAngle * Mathf.SmoothStep(0f, 1f, amount));
    }

    // remember where the cart was at the checkpoint
    public void SaveState()
    {
        savedDistance = distance;
        savedDirection = direction;
        savedWaitLeft = waitLeft;
        savedDropped = dropped;
    }

    // put the cart back where it was at the checkpoint
    public void RestoreState()
    {
        distance = savedDistance;
        direction = savedDirection;
        waitLeft = savedWaitLeft;
        dropped = savedDropped;
        Place();
        SetTip(waitLeft > 0f ? Mathf.Clamp01(Mathf.Min(waitTime - waitLeft, waitLeft) / tipTime) : 0f);
        if (waitLeft > 0f) rollSound.Stop();
        else rollSound.Play();
    }

    // where the cart was at the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join(savedDistance, savedDirection, savedWaitLeft, savedDropped);
    }

    // reads where the cart was at the checkpoint from the continue save
    public void LoadText(string text)
    {
        StateText values = new StateText(text);
        savedDistance = values.Float();
        savedDirection = values.Float();
        savedWaitLeft = values.Float();
        savedDropped = values.Bool();
    }
}