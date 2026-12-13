using UnityEngine;

// a health tonic lying in the level that e puts in the bag for h to drink later
public class HealthPickup : MonoBehaviour, ICheckpointState, IContinueState
{
    private bool wasThere; // true when it was still lying there at the last checkpoint

    // goes into the bag with the pickup sound and hides so a checkpoint can bring it back
    public void Take(PlayerInventory inventory)
    {
        inventory.AddTonic();
        Sfx.Flat(Sfx.Bank.pickupGadget);
        gameObject.SetActive(false);
    }

    // remember if it was still there at the checkpoint
    public void SaveState()
    {
        wasThere = gameObject.activeSelf;
    }

    // show it again if it was there at the checkpoint
    public void RestoreState()
    {
        gameObject.SetActive(wasThere);
    }

    // if it was there at the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join(wasThere);
    }

    // reads from the continue save if it was there at the checkpoint
    public void LoadText(string text)
    {
        wasThere = new StateText(text).Bool();
    }
}