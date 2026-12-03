using UnityEngine;

// a ghost copy of the player that keeps calling guards over until they hit it enough and then blows away like ash
public class Decoy : MonoBehaviour, ICarrierRider
{
    [SerializeField] private GameSettings settings;
    [SerializeField] private Renderer ghost; // the see through model that fades while it breaks up
    [SerializeField] private ParticleSystem ash; // specks the ghost breaks into when hit

    private const float CallInterval = 1f; // s between calls so guards that walk into range come too
    private const float FadeTime = 0.6f; // s the model takes to fade away while the ash flies off
    private const int HitPuff = 12; // ash specks shaken off by a hit that doesn't finish it

    private int enemyMask; // only guards
    private float nextCallTime; // game time of the next call
    private float fadeTimer = -1f; // s into the fade or below 0 while the ghost is whole
    private Material fadeMaterial; // this ghost's own copy of its material so only it fades
    private float startAlpha; // how see through the ghost was before the fade
    private int hitsLeft; // baton hits until it blows away

    // true once the last hit landed so nobody hits it again
    public bool IsGone => fadeTimer >= 0f;

    // build the mask and set how many hits it takes
    private void Awake()
    {
        enemyMask = LayerMask.GetMask("Enemy");
        hitsLeft = settings.decoyHits;
    }

    // calls every guard in range over and again every interval
    private void Update()
    {
        // a hit ghost fades and calls nobody
        if (IsGone)
        {
            Fade();
            return;
        }

        if (Time.time < nextCallTime) return;
        nextCallTime = Time.time + CallInterval;

        Collider[] hits = Physics.OverlapSphere(transform.position, settings.decoySoundRadius, enemyMask, QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            EnemyAI guard = hit.GetComponentInParent<EnemyAI>();
            if (guard != null) guard.AttackDecoy(this);
        }
    }

    // a carrier that carried it tips it out onto the floor where it keeps calling
    public void Release(Vector3 floorPoint)
    {
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(floorPoint, Quaternion.identity);
    }

    // a baton hit shakes off some ash and the last one blows it away
    public void Hit()
    {
        if (IsGone) return;
        hitsLeft--;
        if (hitsLeft <= 0) Dissipate();
        else ash.Emit(HitPuff);
    }

    // the last hit landed so it starts to blow away
    private void Dissipate()
    {
        if (IsGone) return;
        fadeTimer = 0f;
        Sfx.At(Sfx.Bank.decoyDissipate, transform.position, 25f);
        fadeMaterial = ghost.material;
        startAlpha = fadeMaterial.color.a;
        ash.Play();
    }

    // fades the model while the ash flies off then leaves the ash to finish on its own
    private void Fade()
    {
        fadeTimer += Time.deltaTime;
        Color color = fadeMaterial.color;
        color.a = startAlpha * (1f - Mathf.Clamp01(fadeTimer / FadeTime));
        fadeMaterial.color = color;
        if (fadeTimer < FadeTime) return;

        // the ash stays in the world until its specks are gone and then removes itself
        ash.transform.SetParent(null, true);
        Destroy(fadeMaterial);
        Destroy(gameObject);
    }
}