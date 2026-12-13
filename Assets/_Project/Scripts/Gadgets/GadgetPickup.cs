using UnityEngine;

// gadgets lying in the level that e picks up
public class GadgetPickup : MonoBehaviour, ICheckpointState, IContinueState
{
    [SerializeField] private Ability gadget = Ability.Decoy;
    [SerializeField] private int amount = 1; // how many the player gets
    [SerializeField, TextArea] private string note; // tutorial note for the first pickup of this gadget in a run or empty for none

    private bool wasThere; // true when it was still lying there at the last checkpoint

    // which gadget this gives
    public Ability Gadget => gadget;

    // hands the gadgets to the player and hides the pickup so a checkpoint can bring it back
    public void Take(PlayerInventory inventory)
    {
        Sfx.Flat(Sfx.Bank.pickupGadget);
        inventory.Add(gadget, amount);
        gameObject.SetActive(false);

        // the first pickup of each gadget in a run explains it and one taken with the tutorial off doesn't count so the card still shows once it is back on
        if (note == "" || RunState.WasTaught(gadget)) return;
        if (!GameOptions.TutorialOff) RunState.Teach(gadget);
        FindAnyObjectByType<HUD>().ShowNote(note);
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