using UnityEngine;

// a shutter in a wall that rises while its carrier passes and never comes down on the player
public class CarrierGate : MonoBehaviour
{
    [SerializeField] private Carrier carrier;
    [SerializeField] private Transform shutter; // the part that slides up
    [SerializeField] private float openHeight = 1.3f; // m the shutter rises
    [SerializeField] private float openDistance = 2.5f; // m between the cart and the gate while it stays open
    [SerializeField] private float moveTime = 0.5f; // s to open or shut fully
    [SerializeField] private Vector3 gapSize = new Vector3(2f, 1.3f, 1f); // m width height and depth of the gap kept clear of the player

    private Vector3 closedPosition; // shutter position when shut
    private float openAmount; // 0 shut to 1 open
    private int playerMask;

    // remember where the shutter sits when shut
    private void Awake()
    {
        closedPosition = shutter.localPosition;
        playerMask = LayerMask.GetMask("Player");
    }

    // opens for the cart and stays open while the player is under it
    private void Update()
    {
        bool cartNear = Vector3.Distance(carrier.transform.position, transform.position) < openDistance;
        bool playerUnder = Physics.CheckBox(transform.position + Vector3.up * (gapSize.y / 2f), gapSize / 2f, transform.rotation, playerMask, QueryTriggerInteraction.Ignore);
        bool open = cartNear || (openAmount > 0f && playerUnder);
        openAmount = Mathf.MoveTowards(openAmount, open ? 1f : 0f, Time.deltaTime / moveTime);
        shutter.localPosition = closedPosition + Vector3.up * (openHeight * Mathf.SmoothStep(0f, 1f, openAmount));
    }
}