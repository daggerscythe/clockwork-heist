using UnityEngine;

// a trigger that shows a tip on the hud the first time the player walks in and keeps it as a note
[RequireComponent(typeof(Collider))]
public class HintTrigger : MonoBehaviour, IContinueState
{
    [SerializeField, TextArea] private string hint; // what the tip says
    [SerializeField] private HintTrigger[] twins; // other triggers with the same tip that count as shown too
    [SerializeField] private CameraPan pan; // camera move to what the tip is about or empty for none
    [SerializeField] private bool objective; // an objective note that still shows when the tutorial is turned off

    private bool shown; // each tip only shows once

    // the player walking in shows the tip
    private void OnTriggerEnter(Collider other)
    {
        if (shown || !other.CompareTag("Player")) return;
        shown = true;
        foreach (HintTrigger twin in twins) twin.shown = true;
        if (pan != null) pan.Play(hint, !objective);
        else if (objective && GameOptions.TutorialOff) FindAnyObjectByType<HUD>().ShowHint(hint);
        else FindAnyObjectByType<HUD>().ShowNote(hint);
    }

    // if the tip already showed by the checkpoint for the continue save
    public string SaveText()
    {
        return StateText.Join(shown);
    }

    // a tip shown before the checkpoint stays shown in a continued game
    public void LoadText(string text)
    {
        shown = new StateText(text).Bool();
    }
}