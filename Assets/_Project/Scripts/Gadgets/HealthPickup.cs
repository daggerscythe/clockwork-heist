using UnityEngine;

// a health tonic lying in the level that e drinks on the spot
public class HealthPickup : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private float heal = 50f; // health points it gives back

    private bool wasThere; // true when it was still lying there at the last checkpoint

    // gives the health back with a gulp and hides it so a checkpoint can bring it back
    public void Drink(PlayerHealth playerHealth)
    {
        playerHealth.Heal(heal);
        Sfx.Flat(Sfx.Bank.tonicDrink);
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