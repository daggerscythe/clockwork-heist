using UnityEngine;
using UnityEngine.AI;

// guard brain that patrols checks noises chases attacks searches and for whistleblowers raises the alarm
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemySenses))]
public class EnemyAI : MonoBehaviour
{
    private enum State { Patrol, Suspicious, Alerted, Confused, RaisingAlarm }
    private const float LostSightGrace = 1f; // s a chasing guard must go without seeing the player before searching
    private const float BumpDistance = 0.8f; // m between the guard's feet and the player's where a walking guard touches them
    private const float BumpHeight = 1.5f; // m of height difference past which the player is on another floor
    private const float ReachGrace = 0.3f; // m past the attack range the baton still lands when it comes down
    private const float SwingArc = 60f; // degrees each side of straight ahead the baton covers

    [SerializeField] private GameSettings settings;
    [SerializeField] private Transform[] patrolPoints; // leave empty for a guard that stands still
    [SerializeField] private float waitAtPoint = 2f; // s to pause at each patrol point
    [SerializeField] private bool isWhistleblower; // red hat guard that runs for the closest alarm

    private NavMeshAgent agent;
    private EnemySenses senses;
    private PlayerHealth playerHealth;
    private State state;
    private int enemyMask; // only guards
    private int pointIndex;
    private bool isWaiting;
    private float waitUntil; // game time when the guard walks on
    private bool onAlert; // true when the guard knows something is wrong so it chases the player at first sight
    private float searchDuration; // s the next or current look around lasts
    private float searchEndTime; // game time when looking around stops
    private float nextAttackTime; // game time the next hit can land
    private Decoy decoy; // decoy the guard is running at or null
    private bool hasSpottedPlayer; // true from the moment the guard spots the player until he goes back to his route
    private float lostSightTimer; // s a whistleblower has gone without seeing the player since spotting them
    private float nextIdleSound; // game time a calm guard whistles or coughs next
    private Alarm targetAlarm; // alarm a whistleblower is running for
    private bool isPulling; // true once he is at the alarm
    private float pullEndTime; // game time the alarm goes off
    private Vector3 postPosition; // where the guard was placed
    private Quaternion postRotation; // which way the guard was placed facing
    private float lastSawPlayer; // game time a chasing guard last saw the player
    private bool swinging; // true from the start of a swing until the baton comes down
    private float swingHitTime; // game time the baton comes down
    private bool bumped; // true while the guard is walking into the player
    private bool atDecoy; // true while the guard stands at a decoy swinging at it

    // true while the guard is chasing or fighting the player
    public bool IsAlerted => state == State.Alerted;

    // true while the guard is going about its normal routine
    public bool IsCalm => state == State.Patrol;

    // true while a standing whistleblower is running for or pulling an alarm
    public bool IsRaisingAlarm => enabled && state == State.RaisingAlarm;

    // true while a whistleblower is at the alarm hauling the lever
    public bool IsPulling => IsRaisingAlarm && isPulling;

    // true while the guard stands still looking around
    public bool IsSearching => enabled && state == State.Confused;

    // true for the red cap guards
    public bool IsWhistleblower => isWhistleblower;

    // true while the guard remembers spotting the player so he can't be taken by surprise
    public bool HasSpottedPlayer => hasSpottedPlayer;

    // game time of the last swing at the player or a decoy
    public float LastSwingTime { get; private set; } = float.NegativeInfinity;

    // grab components and remember the post
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        senses = GetComponent<EnemySenses>();
        playerHealth = GameObject.FindWithTag("Player").GetComponent<PlayerHealth>();
        enemyMask = LayerMask.GetMask("Enemy");
        postPosition = transform.position;
        postRotation = transform.rotation;
        nextIdleSound = Time.time + Random.Range(Sfx.Bank.guardIdleGapMin, Sfx.Bank.guardIdleGapMax);
    }

    // starts the route unless a guard who lay down on a continued floor already woke up into his search
    private void Start()
    {
        if (state == State.Patrol) StartPatrol();
    }

    // react to what the guard noticed then run the current state
    private void Update()
    {
        // a guard who walks into the player stops and knows they are there except a whistleblower already running
        bumped = WalksIntoPlayer();
        if (bumped && state != State.RaisingAlarm) senses.NoticePlayer();

        // a whistleblower heading for an alarm ignores everything else
        if (state != State.RaisingAlarm) CheckSenses();

        switch (state)
        {
            case State.Patrol: Patrol(); break;
            case State.Suspicious: Suspicious(); break;
            case State.Alerted: Alerted(); break;
            case State.Confused: Confused(); break;
            case State.RaisingAlarm: RaisingAlarm(); break;
        }
    }

    // a noise or a shout sends a guard that is awake and not busy to check the spot
    public void Investigate(Vector3 point)
    {
        if (IgnoresDistractions()) return;
        if (state == State.Patrol) Sfx.Voice(Sfx.Pick(Sfx.Bank.guardHuh), transform.position);
        state = State.Suspicious;
        decoy = null;
        atDecoy = false;
        searchDuration = settings.confusionTime;
        MoveTo(point, settings.enemyWalkSpeed);
    }

    // a decoy pulls a guard that is awake and not busy over at a run to hit it
    public void AttackDecoy(Decoy target)
    {
        // the decoy calls every second so a guard already after it keeps going
        if (IgnoresDistractions() || (state == State.Suspicious && decoy == target)) return;
        state = State.Suspicious;
        decoy = target;
        atDecoy = false;
        swinging = false;
        nextAttackTime = 0f;
        searchDuration = settings.decoyConfusionTime;
        MoveTo(target.transform.position, settings.enemyRunSpeed);
    }

    // gets up calm and looks around before going back to the routine
    public void WakeUp()
    {
        onAlert = false;
        hasSpottedPlayer = false;
        lostSightTimer = 0f;
        StartSearch(settings.wakeSearchTime);
    }

    // a checkpoint respawn puts the guard back at its post calm and unaware
    public void ResetToPost()
    {
        agent.Warp(postPosition);
        transform.rotation = postRotation;
        pointIndex = 0;
        senses.ResetDetection();
        StartPatrol();
    }

    // knocked out guards chasing guards and running whistleblowers do not get distracted
    private bool IgnoresDistractions()
    {
        return !enabled || state == State.Alerted || state == State.RaisingAlarm;
    }

    // alerts from sight bodies and the whistleblower trigger
    private void CheckSenses()
    {
        // a full meter alerts any guard and a guard on alert chases at first sight
        bool spotted = senses.Detection >= 1f || (onAlert && senses.SeesPlayer);
        if (state != State.Alerted && spotted) StartAlert();

        // a body nobody hid raises the alarm unless the guard is already chasing
        if (state != State.Alerted && senses.NewBody != null) ReactToBody(senses.NewBody.transform.position);

        if (isWhistleblower && WantsAlarm()) StartAlarmRun();
    }

    // true when a whistleblower just found a body or has not seen the player for too long since spotting them
    private bool WantsAlarm()
    {
        if (senses.NewBody != null) return true;
        lostSightTimer = hasSpottedPlayer && !senses.SeesPlayer ? lostSightTimer + Time.deltaTime : 0f;
        return lostSightTimer >= settings.lostSightTime;
    }

    // go back to the route or the post and calm down
    private void StartPatrol()
    {
        state = State.Patrol;
        onAlert = false;
        hasSpottedPlayer = false;
        lostSightTimer = 0f;
        isWaiting = false;
        Vector3 target = patrolPoints.Length > 0 ? patrolPoints[pointIndex].position : postPosition;
        MoveTo(target, settings.enemyWalkSpeed);
    }

    // walk the route with a pause at each point or stand at the post
    private void Patrol()
    {
        // now and then a calm guard whistles or coughs so the player can hear where he is
        if (Time.time >= nextIdleSound)
        {
            nextIdleSound = Time.time + Random.Range(Sfx.Bank.guardIdleGapMin, Sfx.Bank.guardIdleGapMax);
            Sfx.Voice(Sfx.Pick(Sfx.Bank.guardIdle), transform.position, Sfx.Bank.guardIdleRange);
        }

        if (!Arrived()) return;

        // a stationary guard turns back to the way it was placed
        if (patrolPoints.Length == 0)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, postRotation, agent.angularSpeed * Time.deltaTime);
            return;
        }

        // just arrived so start the pause
        if (!isWaiting)
        {
            isWaiting = true;
            waitUntil = Time.time + waitAtPoint;
            return;
        }

        // pause is over so go to the next point and loop back to the first after the last
        if (Time.time < waitUntil) return;
        isWaiting = false;
        pointIndex = (pointIndex + 1) % patrolPoints.Length;
        MoveTo(patrolPoints[pointIndex].position, settings.enemyWalkSpeed);
    }

    // swing at a decoy until it is gone or look around once the spot is reached
    private void Suspicious()
    {
        // a swing under way lands when the baton comes down even if the decoy went in the meantime
        if (swinging)
        {
            if (Time.time < swingHitTime) return;
            swinging = false;
            if (decoy != null) decoy.Hit();
        }

        // a guard standing at a decoy that is gone looks around right there
        if (atDecoy && (decoy == null || decoy.IsGone))
        {
            decoy = null;
            atDecoy = false;
            StartSearch(searchDuration);
            return;
        }

        // a decoy someone else finished is no longer a target but the guard still goes to look
        if (decoy != null && decoy.IsGone) decoy = null;

        // in reach the guard stops and keeps swinging until the decoy is gone
        if (decoy != null && Vector3.Distance(transform.position, decoy.transform.position) <= settings.enemyAttackRange)
        {
            atDecoy = true;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            FaceTowards(decoy.transform.position);
            if (Time.time >= nextAttackTime) StartSwing();
            return;
        }

        // a decoy out of reach is followed even if it rides away on a carrier
        if (decoy != null)
        {
            atDecoy = false;
            agent.isStopped = false;
            agent.SetDestination(decoy.transform.position);
        }

        if (Arrived()) StartSearch(searchDuration);
    }

    // a camera that saw a body sends the guard running over on alert without a shout
    public void CameraSawBody(Vector3 point)
    {
        if (IgnoresDistractions()) return;
        GoToBody(point);
    }

    // a body puts the guard on alert so it shouts runs over and searches around it
    private void ReactToBody(Vector3 point)
    {
        Shout(point);
        GoToBody(point);
    }

    // on alert the guard runs to a body and searches around it
    private void GoToBody(Vector3 point)
    {
        onAlert = true;
        state = State.Suspicious;
        decoy = null;
        atDecoy = false;
        searchDuration = settings.bodySearchTime;
        MoveTo(point, settings.enemyRunSpeed);
    }

    // shout to nearby guards and start the chase
    private void StartAlert()
    {
        state = State.Alerted;
        onAlert = true;
        hasSpottedPlayer = true;
        swinging = false;
        agent.isStopped = false;
        agent.speed = settings.enemyRunSpeed;
        nextAttackTime = Time.time + settings.enemyAttackInterval;
        lastSawPlayer = Time.time;
        Shout(senses.LastSeenPosition);
    }

    // nearby guards come to check the point but still need to spot the player themselves
    private void Shout(Vector3 point)
    {
        Sfx.Voice(Sfx.Pick(Sfx.Bank.guardHey), transform.position);
        Collider[] hits = Physics.OverlapSphere(transform.position, settings.alertShoutRadius, enemyMask, QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            EnemyAI guard = hit.GetComponentInParent<EnemyAI>();
            if (guard != null && guard != this) guard.Investigate(point);
        }
    }

    // chase while the player is seen and hit them when close or run to where they were last seen
    private void Alerted()
    {
        Vector3 target = senses.LastSeenPosition;

        // a swing already under way lands or misses whatever the guard sees now
        if (swinging && Time.time >= swingHitTime) LandSwing();

        if (!senses.SeesPlayer && !bumped)
        {
            // the path already leads to the last seen spot so just keep going and search there
            agent.isStopped = false;
            if (Arrived() && Time.time - lastSawPlayer > LostSightGrace) StartSearch(settings.confusionTime);
            return;
        }

        lastSawPlayer = Time.time;
        agent.SetDestination(target);
        bool inReach = Vector3.Distance(transform.position, target) <= settings.enemyAttackRange;
        agent.isStopped = inReach;

        // still running so the first hit waits a full interval after reaching the player
        if (!inReach)
        {
            nextAttackTime = Time.time + settings.enemyAttackInterval;
            return;
        }

        agent.velocity = Vector3.zero; // stop dead so the guard never slides into the player

        FaceTowards(target);
        if (!swinging && Time.time >= nextAttackTime) StartSwing();
    }

    // raises the baton and plays the whole swing so the hit only lands when it comes down
    private void StartSwing()
    {
        swinging = true;
        swingHitTime = Time.time + settings.enemySwingHitTime;
        nextAttackTime = Time.time + settings.enemyAttackInterval;
        LastSwingTime = Time.time;
        Sfx.At(Sfx.Bank.batonSwing, transform.position);
    }

    // the baton comes down and only hurts the player if they are still in reach and in front of him
    private void LandSwing()
    {
        swinging = false;
        Vector3 toPlayer = playerHealth.transform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.magnitude > settings.enemyAttackRange + ReachGrace) return;
        if (Vector3.Angle(transform.forward, toPlayer) > SwingArc) return;
        playerHealth.TakeDamage(settings.enemyHitDamage);
    }

    // true when the guard is walking toward the player and close enough to touch them
    private bool WalksIntoPlayer()
    {
        Vector3 toPlayer = playerHealth.transform.position - transform.position;
        if (Mathf.Abs(toPlayer.y) > BumpHeight) return false;
        toPlayer.y = 0f;
        if (toPlayer.magnitude > BumpDistance) return false;
        Vector3 heading = agent.desiredVelocity;
        heading.y = 0f;
        return heading.sqrMagnitude > 0.01f && Vector3.Dot(heading.normalized, toPlayer.normalized) > 0.3f;
    }

    // stop and look around for a while
    private void StartSearch(float duration)
    {
        state = State.Confused;
        searchDuration = duration;
        searchEndTime = Time.time + duration;
        agent.ResetPath();
    }

    // turn one full circle over the search time then go back to the routine
    private void Confused()
    {
        transform.Rotate(0f, 360f / searchDuration * Time.deltaTime, 0f);
        if (Time.time < searchEndTime) return;
        Sfx.Voice(Sfx.Pick(Sfx.Bank.guardGiveUp), transform.position);
        StartPatrol();
    }

    // heads for the closest alarm at a run and a level without alarms changes nothing
    private void StartAlarmRun()
    {
        targetAlarm = Alarm.Closest(transform.position, gameObject.scene);
        if (targetAlarm == null) return;
        state = State.RaisingAlarm;
        decoy = null;
        isPulling = false;
        MoveTo(targetAlarm.PullPoint, settings.enemyRunSpeed);
    }

    // runs to the alarm then pulls it for a moment which ends the game unless he is stopped
    private void RaisingAlarm()
    {
        if (!isPulling)
        {
            // the player standing in his way blocks him without being pushed
            agent.isStopped = bumped;
            if (bumped) agent.velocity = Vector3.zero;

            if (!Arrived()) return;
            isPulling = true;
            pullEndTime = Time.time + settings.alarmPullTime;
        }

        FaceTowards(targetAlarm.transform.position);
        if (Time.time >= pullEndTime) targetAlarm.Pull();
    }

    // un-pause the agent and send it somewhere at a speed
    private void MoveTo(Vector3 point, float speed)
    {
        agent.isStopped = false;
        agent.speed = speed;
        agent.SetDestination(point);
    }

    // true when the agent has reached where it was going
    private bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance;
    }

    // turns the guard on the spot toward a point
    private void FaceTowards(Vector3 point)
    {
        Vector3 flat = point - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), agent.angularSpeed * Time.deltaTime);
    }

    // draws the patrol route in the scene view when selected
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Vector3 from = patrolPoints[i].position;
            Vector3 to = patrolPoints[(i + 1) % patrolPoints.Length].position;
            Gizmos.DrawLine(from, to);
            Gizmos.DrawWireSphere(from, 0.2f);
        }
    }
}