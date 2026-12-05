using UnityEngine;

// what the player is after on this floor shown under the pause menu
public class LevelObjective : MonoBehaviour
{
    [SerializeField] private ObjectivePickup objective; // the thing to take on this floor
    [SerializeField] private string beforeText = "Get the keycard from the manager's office."; // until it is taken
    [SerializeField] private string afterText = "Reach the service shaft at the top of the construction site."; // once it is taken

    // the line for the pause menu right now
    public string Text => objective != null && objective.EverTaken ? afterText : beforeText;
}