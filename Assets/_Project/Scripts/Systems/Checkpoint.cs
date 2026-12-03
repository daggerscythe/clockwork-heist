using UnityEngine;

// a trigger the player walks through to save where they come back after a game over
[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour, IContinueState
{
    [SerializeField] private Transform spawnPoint; // where and which way the player comes back

    private bool reached; // only the first pass counts

    // the player walking in saves the spot once
    private void OnTriggerEnter(Collider other)
    {
        if (reached || !other.CompareTag("Player")) return;
        reached = true;
        GameManager.Instance.SetCheckpoint(spawnPoint.position, spawnPoint.rotation);
    }

    // if the player already passed it for the continue save
    public string SaveText()
    {
        return StateText.Join(reached);
    }

    // a checkpoint passed before stays passed in a continued game
    public void LoadText(string text)
    {
        reached = new StateText(text).Bool();
    }
}