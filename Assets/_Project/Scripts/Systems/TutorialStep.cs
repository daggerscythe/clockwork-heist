using UnityEngine;

// one place the tutorial arrow leads to either a spot to reach or something to pick up
public class TutorialStep : MonoBehaviour
{
    [SerializeField] private GameObject takeTarget; // pickup or objective that finishes the step once taken or empty for a spot to reach
    [SerializeField] private float reachRadius = 1.5f; // m from this spot the player must come when there is nothing to take
    [SerializeField] private float arrowHeight = 1f; // m above the step the arrow points at

    private GadgetPickup gadgetPickup; // the take target when it is a gadget or null

    // true once the thing to take is gone
    public bool IsTaken => takeTarget != null && !takeTarget.activeInHierarchy;

    // where the arrow points
    public Vector3 ArrowPoint => (takeTarget != null ? takeTarget.transform.position : transform.position) + Vector3.up * arrowHeight;

    // a gadget to take is remembered so another pickup of the same gadget can finish the step
    private void Awake()
    {
        if (takeTarget != null) gadgetPickup = takeTarget.GetComponent<GadgetPickup>();
    }

    // true once the thing is taken or its gadget was explained by another pickup or the player stands close enough
    public bool IsDone(Vector3 player)
    {
        if (gadgetPickup != null && RunState.WasTaught(gadgetPickup.Gadget)) return true;
        if (takeTarget != null) return IsTaken;
        return Vector3.Distance(player, transform.position) <= reachRadius;
    }
}