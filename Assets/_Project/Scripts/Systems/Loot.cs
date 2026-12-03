using UnityEngine;

// coins a guard carries or a pile lying in the level
public class Loot : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private int coins = 10; // coins inside
    [SerializeField] private bool removeWhenEmpty; // tick for coin piles so they disappear once taken
    [SerializeField] private ObjectivePickup carriedKey; // objective a guard carries like a door key taken with his coins or empty

    private int savedCoins; // coins at the last checkpoint

    // true while there is anything left to take
    public bool HasCoins => coins > 0 || (carriedKey != null && !carriedKey.IsTaken);

    // hands over every coin and the key if there is one and hides a pile once it is empty
    public int TakeAll()
    {
        if (carriedKey != null && !carriedKey.IsTaken) carriedKey.Take();
        int taken = coins;
        coins = 0;
        if (removeWhenEmpty) gameObject.SetActive(false);
        return taken;
    }

    // remember the coins at the checkpoint
    public void SaveState()
    {
        savedCoins = coins;
    }

    // coins come back and a pile shows again if it had any at the checkpoint
    public void RestoreState()
    {
        coins = savedCoins;
        if (removeWhenEmpty) gameObject.SetActive(coins > 0);
    }

    // the coins at the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join(savedCoins);
    }

    // reads the coins at the checkpoint from the continue save
    public void LoadText(string text)
    {
        savedCoins = new StateText(text).Int();
    }
}