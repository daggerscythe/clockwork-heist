using System.Collections.Generic;
using UnityEngine;

// a wall camera that sweeps follows the player once its meter is full stares at bodies it spots calls nearby guards and can be hacked
public class SecurityCamera : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private GameSettings settings;
    [SerializeField] private Transform head; // part that turns side to side
    [SerializeField] private MeshFilter lens; // where it looks from and where the see through cone is drawn
    [SerializeField] private Camera feedCamera; // draws the feed for the hack
    [SerializeField] private Transform[] props; // things in view the hack can change and each needs a collider
    [SerializeField] private float tilt = 30f; // degrees the head looks down
    [SerializeField] private float sweepAngle = 45f; // degrees to each side of where it was placed facing
    [SerializeField] private float sweepTime = 8f; // s for one sweep there and back
    [SerializeField] private float followAngle = 80f; // degrees to each side of where it was placed facing it can turn to follow
    [SerializeField] private float maxTilt = 55f; // degrees down it can tilt to follow
    [SerializeField] private Color calmColor = new Color(1f, 1f, 1f, 0.08f); // cone while it sees nothing
    [SerializeField] private Color spottingColor = new Color(1f, 0.85f, 0.2f, 0.2f); // cone with a full meter
    [SerializeField] private Color reportingColor = new Color(1f, 0.2f, 0.2f, 0.25f); // cone while it calls guards
    [SerializeField] private Color hackedColor = new Color(0.3f, 1f, 0.4f, 0.1f); // cone once hacked

    private const float HeadBelowTop = 0.2f; // m from the top of the player capsule to their eyes
    private const int ConeSides = 24; // points around the end of the cone
    private const float BodyHeight = 0.4f; // m above the floor a lying body is looked at
    private const float BodyMoved = 0.5f; // m a watched body can shift before the camera lets it go

    // every active camera so the haze can check them
    public static readonly List<SecurityCamera> All = new List<SecurityCamera>();

    private PlayerStealth playerStealth;
    private CharacterController playerBody;
    private Material coneMaterial; // this camera's own copy so cameras color their cones apart
    private Mesh cone; // the see through cone that gets cut short at walls every frame
    private Vector3[] coneVertices; // tip then the ring in lens space
    private Vector3[] coneDirections; // lens space direction of each ring edge at full length
    private int sightMask; // things that block the view
    private int enemyMask; // only guards
    private float sweepClock; // s into the sweep
    private float yaw; // degrees the head is turned from where it was placed facing
    private float pitch; // degrees the head looks down
    private float reportEndTime; // game time the camera can call guards again
    private Vector3 lastSeenPosition; // player feet the last time it saw them
    private EnemyHealth watchedBody; // body the camera stares at until it moves or null
    private Vector3 watchedSpot; // where that body was lying
    private bool following; // true from a full meter until the meter drains after losing the player
    private readonly HashSet<EnemyHealth> knownBodies = new HashSet<EnemyHealth>(); // bodies this camera already reported
    private readonly List<EnemyHealth> savedBodies = new List<EnemyHealth>(); // bodies it knew about at the last checkpoint
    private bool savedHacked; // true if it was hacked at the last checkpoint

    // 0 means it has not noticed the player and 1 means it calls the guards
    public float Detection { get; private set; }

    // true on frames the player is in view
    public bool SeesPlayer { get; private set; }

    // true once hacked so it can never see the player again
    public bool IsHacked { get; private set; }

    // game time another hack try is allowed after a failure
    public float RetryTime { get; private set; }

    // true when the retry wait is over
    public bool CanRetry => Time.time >= RetryTime;

    // the camera that draws the hack feed
    public Camera FeedCamera => feedCamera;

    // things in view the hack can change
    public Transform[] Props => props;

    // find the player build the cone and aim the head
    private void Awake()
    {
        GameObject player = GameObject.FindWithTag("Player");
        playerStealth = player.GetComponent<PlayerStealth>();
        playerBody = player.GetComponent<CharacterController>();
        sightMask = ~LayerMask.GetMask("Player", "Enemy", "ShadowVolume", "Ignore Raycast", "Interactable", "Glass");
        enemyMask = LayerMask.GetMask("Enemy");

        cone = BuildCone();
        lens.mesh = cone;
        coneMaterial = lens.GetComponent<MeshRenderer>().material;
        coneMaterial.color = calmColor;
        feedCamera.enabled = false;
        pitch = tilt;
        AimHead();
    }

    // join the list while in the world
    private void OnEnable()
    {
        All.Add(this);
    }

    // leave the list when the floor unloads
    private void OnDisable()
    {
        All.Remove(this);
    }

    // sweeps while its meter fills then follows the player once it is full or stares at a body it found
    private void Update()
    {
        // while the player holds its feed the camera is theirs so it sees nothing and holds still
        if (feedCamera.enabled)
        {
            SeesPlayer = false;
            Detection = 0f;
            return;
        }

        SeesPlayer = CanSeePlayer(out float distance);

        // a hacked camera only sweeps and calls nobody
        if (IsHacked)
        {
            Sweep();
            coneMaterial.color = hackedColor;
            return;
        }

        LookForBody();

        if (SeesPlayer)
        {
            lastSeenPosition = playerBody.transform.position;
            Detection = Mathf.Clamp01(Detection + Time.deltaTime / TimeToDetect(distance));
        }
        else Detection = Mathf.Clamp01(Detection - settings.meterDrainPerSecond * Time.deltaTime);

        if (SeesPlayer && Detection >= 1f) FollowPlayer();
        else if (watchedBody != null) WatchBody();

        // after following it holds where it lost the player until the meter drains and otherwise it keeps sweeping even while the meter fills
        else if (!following || Detection <= 0f)
        {
            following = false;
            Sweep();
        }

        coneMaterial.color = Time.time < reportEndTime ? reportingColor : Color.Lerp(calmColor, spottingColor, Detection);
    }

    // turns after the player it caught and calls guards at once and again every report time while it still sees them
    private void FollowPlayer()
    {
        following = true;
        TurnTowards(lastSeenPosition + Vector3.up * (playerBody.height / 2f));
        if (Time.time >= reportEndTime) Report(lastSeenPosition, false);
    }

    // a downed guard in view that this camera hasn't reported yet calls guards over and the camera stares at him
    private void LookForBody()
    {
        foreach (EnemyHealth other in EnemyHealth.All)
        {
            if (!other.IsDown || other.IsHidden || knownBodies.Contains(other)) continue;

            Vector3 point = other.transform.position + Vector3.up * BodyHeight;
            if (Vector3.Distance(lens.transform.position, point) > settings.cameraRange || !IsVisible(point)) continue;

            knownBodies.Add(other);
            watchedBody = other;
            watchedSpot = other.transform.position;
            Report(point, true);
            return;
        }
    }

    // stares at the watched body until it wakes up or is picked up hidden or moved
    private void WatchBody()
    {
        bool moved = Vector3.Distance(watchedBody.transform.position, watchedSpot) > BodyMoved;
        if (!watchedBody.isActiveAndEnabled || !watchedBody.IsDown || watchedBody.IsHidden || moved)
        {
            watchedBody = null;
            return;
        }
        TurnTowards(watchedBody.transform.position + Vector3.up * BodyHeight);
    }

    // a won hack blinds the camera to the player for good
    public void Hack()
    {
        IsHacked = true;
        Detection = 0f;
        reportEndTime = 0f;
        watchedBody = null;
        following = false;
    }

    // a lost hack makes the player wait before trying this camera again
    public void FailHack()
    {
        RetryTime = Time.time + settings.hackRetryDelay;
    }

    // turns to the middle of the sweep and starts drawing the feed
    public void StartFeed(RenderTexture target)
    {
        sweepClock = 0f;
        yaw = 0f;
        pitch = tilt;
        AimHead();
        feedCamera.targetTexture = target;
        feedCamera.enabled = true;
    }

    // stops drawing the feed
    public void StopFeed()
    {
        feedCamera.enabled = false;
        feedCamera.targetTexture = null;
    }

    // remember if it was hacked and which bodies it knew about at the checkpoint
    public void SaveState()
    {
        savedHacked = IsHacked;
        savedBodies.Clear();
        savedBodies.AddRange(knownBodies);
    }

    // back to hacked or not as at the checkpoint with an empty meter no wait and back on its sweep
    public void RestoreState()
    {
        IsHacked = savedHacked;
        Detection = 0f;
        reportEndTime = 0f;
        RetryTime = 0f;
        knownBodies.Clear();
        knownBodies.UnionWith(savedBodies);
        watchedBody = null;
        following = false;
        yaw = SweepYaw();
        pitch = tilt;
        AimHead();
    }

    // if it was hacked and the bodies it knew at the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join(savedHacked, SaveFile.IdsOf(savedBodies));
    }

    // reads both from the continue save
    public void LoadText(string text)
    {
        StateText values = new StateText(text);
        savedHacked = values.Bool();
        savedBodies.Clear();
        savedBodies.AddRange(SaveFile.GuardsWithIds(values.Rest()));
    }

    // guards in range come to check where the player was seen but still have to spot them themselves and a body sends them running on alert
    private void Report(Vector3 point, bool body)
    {
        Sfx.At(Sfx.Bank.cameraSpotted, lens.transform.position);
        reportEndTime = Time.time + settings.cameraReportTime;

        Collider[] hits = Physics.OverlapSphere(transform.position, settings.cameraAlertRadius, enemyMask, QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            EnemyAI guard = hit.GetComponentInParent<EnemyAI>();
            if (guard == null) continue;
            if (body) guard.CameraSawBody(point);
            else guard.Investigate(point);
        }
    }

    // moves the sweep on and turns the head onto it at the turn speed so it eases back after following
    private void Sweep()
    {
        sweepClock += Time.deltaTime;
        Turn(SweepYaw(), tilt);
    }

    // a sine wave so the sweep slows down at each end
    private float SweepYaw()
    {
        return sweepAngle * Mathf.Sin(sweepClock * 2f * Mathf.PI / sweepTime);
    }

    // turns the head toward a point but never past how far it can turn or tilt
    private void TurnTowards(Vector3 point)
    {
        Vector3 local = head.parent.InverseTransformDirection(point - lens.transform.position);
        float wantedYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -followAngle, followAngle);
        float wantedPitch = Mathf.Clamp(-Mathf.Asin(local.normalized.y) * Mathf.Rad2Deg, 0f, maxTilt);
        Turn(wantedYaw, wantedPitch);
    }

    // moves the head angles toward the wanted ones at the turn speed
    private void Turn(float wantedYaw, float wantedPitch)
    {
        float step = settings.cameraTurnSpeed * Time.deltaTime;
        yaw = Mathf.MoveTowards(yaw, wantedYaw, step);
        pitch = Mathf.MoveTowards(pitch, wantedPitch, step);
        AimHead();
    }

    // puts the head at its angles
    private void AimHead()
    {
        head.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    // true when the player is in range and their head or chest is in the cone with nothing in the way
    private bool CanSeePlayer(out float distance)
    {
        Vector3 feet = playerBody.transform.position;
        Vector3 playerHead = feet + Vector3.up * (playerBody.height - HeadBelowTop);
        Vector3 chest = feet + Vector3.up * (playerBody.height / 2f);

        distance = Vector3.Distance(lens.transform.position, chest);
        if (distance > settings.cameraRange) return false;

        return IsVisible(playerHead) || IsVisible(chest);
    }

    // one point counts when it is inside the cone and the line to it is clear
    private bool IsVisible(Vector3 point)
    {
        Vector3 eye = lens.transform.position;
        bool inCone = Vector3.Angle(lens.transform.forward, point - eye) <= settings.cameraConeAngle / 2f;
        return inCone && !Physics.Linecast(eye, point, sightMask, QueryTriggerInteraction.Ignore);
    }

    // s to fill the meter at this distance after the player stealth multiplier
    private float TimeToDetect(float distance)
    {
        float t = Mathf.InverseLerp(settings.closeDistance, settings.cameraRange, distance);
        float baseTime = Mathf.Lerp(settings.detectTimeClose, settings.detectTimeFar, t);
        return baseTime * playerStealth.DetectTimeMultiplier;
    }

    // cuts every edge of the cone where it hits a wall or floor so it never shows through to the next room
    private void LateUpdate()
    {
        Vector3 eye = lens.transform.position;
        for (int i = 0; i < coneDirections.Length; i++)
        {
            Vector3 direction = lens.transform.TransformDirection(coneDirections[i]).normalized;
            float length = settings.cameraRange;
            if (Physics.Raycast(eye, direction, out RaycastHit hit, length, sightMask, QueryTriggerInteraction.Ignore))
                length = hit.distance;
            coneVertices[i + 1] = lens.transform.InverseTransformPoint(eye + direction * length);
        }
        cone.vertices = coneVertices;
        cone.RecalculateBounds();
    }

    // a cone with its tip at the lens whose edges are as long as the camera range
    private Mesh BuildCone()
    {
        float half = settings.cameraConeAngle / 2f * Mathf.Deg2Rad;
        float radius = settings.cameraRange * Mathf.Sin(half);
        float length = settings.cameraRange * Mathf.Cos(half);

        // point 0 is the tip at the lens and the rest make the ring at the far end
        coneVertices = new Vector3[ConeSides + 1];
        coneDirections = new Vector3[ConeSides];
        int[] triangles = new int[ConeSides * 3];
        for (int i = 0; i < ConeSides; i++)
        {
            float angle = i * 2f * Mathf.PI / ConeSides;
            coneVertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, length);
            coneDirections[i] = coneVertices[i + 1] / settings.cameraRange;
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = (i + 1) % ConeSides + 1;
        }

        Mesh mesh = new Mesh { name = "CameraCone", vertices = coneVertices, triangles = triangles };
        mesh.MarkDynamic();
        mesh.RecalculateBounds();
        return mesh;
    }

    // draws the middle and both ends of the sweep in the scene view when selected
    private void OnDrawGizmosSelected()
    {
        if (lens == null || settings == null) return;

        Gizmos.color = Color.yellow;
        foreach (float yaw in new[] { -sweepAngle, 0f, sweepAngle })
        {
            Vector3 direction = transform.rotation * Quaternion.Euler(tilt, yaw, 0f) * Vector3.forward;
            Gizmos.DrawRay(lens.transform.position, direction * settings.cameraRange);
        }
    }
}