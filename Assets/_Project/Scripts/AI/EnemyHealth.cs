using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// guard health and being knocked out killed carried hidden and woken up
[RequireComponent(typeof(EnemyAI))]
public class EnemyHealth : MonoBehaviour, ICheckpointState, IContinueState
{
    private enum Condition { Alive, KnockedOut, Dead }

    [SerializeField] private GameSettings settings;
    [SerializeField] private Transform model; // guard model and body collider that hide in a stash
    [SerializeField] private Transform body; // capsule collider that lies down when the guard goes down
    [SerializeField] private GameObject detectionMeter;

    private const float LyingHeight = 0.4f; // m the lying body collider sits above the floor
    private const float StandUpSearch = 2f; // m to look for walkable floor when getting up
    private float thudTime = -1f; // game time the fall thud plays or below 0 when none is waiting
    
    // s into the fall when the body hits the floor
    public const float FallTime = 0.7f;

    // every active guard so others can look for bodies
    public static readonly List<EnemyHealth> All = new List<EnemyHealth>();

    private EnemyAI ai;
    private EnemySenses senses;
    private GuardAnimator guardAnimator;
    private NavMeshAgent agent;
    private Condition condition;
    private float health; // health points
    private float wakeLeft; // s until a knocked out guard gets up
    private Condition savedCondition; // how the guard was at the last checkpoint
    private Vector3 savedPosition; // where a downed guard lay at the last checkpoint
    private Quaternion savedRotation; // how a downed guard lay at the last checkpoint
    private bool savedHidden; // true if he was in a stash at the last checkpoint
    private float savedWakeLeft; // s a knocked out guard had left at the last checkpoint
    private Vector3 bodyStandPosition; // where the body collider sits while standing

    // true while standing and able to act
    public bool IsAlive => condition == Condition.Alive;

    // true for knocked out or dead guards which count as bodies
    public bool IsDown => condition != Condition.Alive;

    // true only for knocked out guards that will wake up
    public bool IsKnockedOut => condition == Condition.KnockedOut;

    // true while stuffed in a stash where guards cannot see it
    public bool IsHidden { get; private set; }

    // game time the guard last went down
    public float DownTime { get; private set; } = -1f;

    // where the body collider is which is the middle of a lying body
    public Vector3 BodyPosition => body.position;

    // 1 right after the knock out and 0 when it wakes
    public float WakeFraction => wakeLeft / settings.knockoutDuration;

    // grab the other guard parts and start at full health
    private void Awake()
    {
        ai = GetComponent<EnemyAI>();
        senses = GetComponent<EnemySenses>();
        guardAnimator = GetComponent<GuardAnimator>();
        agent = GetComponent<NavMeshAgent>();
        health = settings.enemyMaxHealth;
        bodyStandPosition = body.localPosition;
    }

    // join the list while in the world
    private void OnEnable()
    {
        All.Add(this);
    }

    // leave the list while carried or destroyed
    private void OnDisable()
    {
        All.Remove(this);
    }

    // counts down to waking up and this stops while carried because the guard is turned off
    private void Update()
    {
        // play the thud when the falling body reaches the floor
        if (thudTime >= 0f && Time.time >= thudTime)
        {
            thudTime = -1f;
            Sfx.At(Sfx.Bank.bodyDrop, transform.position);
        }
        if (!IsKnockedOut) return;
        wakeLeft -= Time.deltaTime;
        if (wakeLeft <= 0f) WakeUp();
    }

    // true when the guard is not chasing has not spotted the player since his last patrol and the point is outside his cone
    public bool IsUnaware(Vector3 point)
    {
        return IsAlive && !ai.IsAlerted && !ai.HasSpottedPlayer && !senses.InCone(point);
    }

    // a blade hit in open combat which also shows the guard where the player is
    public void TakeDamage(float amount)
    {
        if (!IsAlive) return;
        health -= amount;
        if (health <= 0f)
        {
            Kill();
            return;
        }

        Sfx.Voice(Sfx.Pick(Sfx.Bank.guardHurt), transform.position);
        senses.NoticePlayer();
    }

    // dead for good with no timer and a guard already out cold is finished off without falling again
    public void Kill()
    {
        if (IsAlive) Fall();
        GoDown(Condition.Dead);
    }

    // out cold until the timer runs out
    public void KnockOut()
    {
        Fall();
        wakeLeft = settings.knockoutDuration;
        GoDown(Condition.KnockedOut);
    }

    // starts the fall and the thud when the body reaches the floor
    private void Fall()
    {
        DownTime = Time.time;
        thudTime = Time.time + FallTime;
    }

    // picked up by the player so the whole guard leaves the world for now
    public void PickUp()
    {
        gameObject.SetActive(false);
        thudTime = -1f;
    }

    // put back on the floor at a spot
    public void Drop(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
    }

    // put into a stash where no guard can see it but the timer keeps going
    public void Hide(Vector3 position, Quaternion rotation)
    {
        Drop(position, rotation);
        IsHidden = true;
        model.gameObject.SetActive(false);
    }

    // remembers how this guard was when the player reached the checkpoint
    public void SaveState()
    {
        savedCondition = condition;
        savedPosition = transform.position;
        savedRotation = transform.rotation;
        savedHidden = IsHidden;
        savedWakeLeft = wakeLeft;
    }

    // a guard standing at the checkpoint gets up fresh at his post and a downed one lies back where he was
    public void RestoreState()
    {
        gameObject.SetActive(true);
        guardAnimator.Snap();

        if (savedCondition == Condition.Alive)
        {
            health = settings.enemyMaxHealth;
            StandUp();
            ai.ResetToPost();
            return;
        }

        transform.SetPositionAndRotation(savedPosition, savedRotation);
        wakeLeft = savedWakeLeft;
        GoDown(savedCondition);
        IsHidden = savedHidden;
        model.gameObject.SetActive(!savedHidden);
        thudTime = -1f;
    }

    // how the guard was at the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join((int)savedCondition, savedPosition, savedRotation, savedHidden, savedWakeLeft);
    }

    // reads how the guard was at the checkpoint from the continue save
    public void LoadText(string text)
    {
        StateText values = new StateText(text);
        savedCondition = (Condition)values.Int();
        savedPosition = values.Vector();
        savedRotation = values.Rotation();
        savedHidden = values.Bool();
        savedWakeLeft = values.Float();
    }

    // turns the guard into a body lying on the floor while the guard animator plays the fall
    private void GoDown(Condition newCondition)
    {
        condition = newCondition;
        SetBrain(false);

        // the collider lies forward along the ground where the model falls
        body.localPosition = new Vector3(0f, LyingHeight, bodyStandPosition.y);
        body.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // gets up on his own and looks around
    private void WakeUp()
    {
        Sfx.Voice(Sfx.Pick(Sfx.Bank.guardWakeUp), transform.position);
        StandUp();
        ai.WakeUp();
    }

    // back on his feet on walkable floor with his brain on
    private void StandUp()
    {
        condition = Condition.Alive;
        IsHidden = false;
        model.gameObject.SetActive(true);
        body.localPosition = bodyStandPosition;
        body.localRotation = Quaternion.identity;

        // stand on the closest walkable floor so the agent can start again
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, StandUpSearch, NavMesh.AllAreas))
            transform.position = hit.position;

        SetBrain(true);
    }

    // turns the brain movement and meter on or off together
    private void SetBrain(bool on)
    {
        ai.enabled = on;
        senses.enabled = on;
        agent.enabled = on;
        detectionMeter.SetActive(on);
    }
}