using System.Collections.Generic;
using TMPro;
using UnityEngine;

// runs game over and puts the player and the level back the way they were at the last checkpoint
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // true from a game over until the respawn
    public bool IsOver => isOver;

    [SerializeField] private GameSettings settings;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerInteract playerInteract;
    [SerializeField] private HUD hud;
    [SerializeField] private Behaviour[] playerScripts; // switched off during game over so no input gets through
    [SerializeField] private GameObject gameOverScreen;
    [SerializeField] private TMP_Text gameOverText;
    [SerializeField] private GameObject checkpointNotice;

    private const float NoticeTime = 2f; // real s the checkpoint notice stays up
    private const float RestartDelay = 0.1f; // real s a restart waits so every script sees the run end before the respawn

    private readonly List<MonoBehaviour> savedObjects = new List<MonoBehaviour>(); // everything that saved its state at the checkpoint
    private Vector3 checkpointPosition;
    private Quaternion checkpointRotation;
    private bool isOver;
    private float respawnTime; // real time when the respawn happens
    private float noticeEndTime; // real time when the checkpoint notice hides

    // there is only one of these
    private void Awake()
    {
        Instance = this;
        gameOverScreen.SetActive(false);
        checkpointNotice.SetActive(false);
    }

    // the level start is the first checkpoint and a continued game first puts the level back the way it was at the saved one
    private void Start()
    {
        if (SaveFile.LoadInto(out Vector3 position, out Quaternion rotation))
        {
            player.TeleportTo(position);
            player.transform.rotation = rotation;
        }
        SaveCheckpoint(player.transform.position, player.transform.rotation);
    }

    // waits in real time because game time is frozen during game over
    private void Update()
    {
        if (isOver && Time.unscaledTime >= respawnTime) Respawn();
        if (checkpointNotice.activeSelf && Time.unscaledTime >= noticeEndTime) checkpointNotice.SetActive(false);

        // a player who slipped out of the level ends the run instead of falling forever
        if (!IsInsideWorld(player.transform.position)) GameOver("You fell out of the world... somehow...");
    }

    // a checkpoint trigger saves the spot and the level and says so
    public void SetCheckpoint(Vector3 position, Quaternion rotation)
    {
        SaveCheckpoint(position, rotation);
        Sfx.Ui(Sfx.Bank.uiCheckpoint);
        checkpointNotice.SetActive(true);
        noticeEndTime = Time.unscaledTime + NoticeTime;
    }

    // saves again at the same checkpoint so what the player just bought is kept
    public void SaveAgain()
    {
        SaveCheckpoint(checkpointPosition, checkpointRotation);
    }

    // freezes the game shows why it ended plays the given sound or the game over sting and respawns after a short wait
    public void GameOver(string reason, AudioClip sound = null)
    {
        if (isOver) return;
        Sfx.Flat(sound != null ? sound : Sfx.Bank.gameOverSting);
        EndRun(settings.gameOverDelay);
        gameOverText.text = reason;
        gameOverScreen.SetActive(true);
    }

    // the pause menu restart goes straight to the respawn with no game over screen
    public void RestartFromCheckpoint()
    {
        if (isOver) return;
        EndRun(RestartDelay);
    }

    // freezes the game and takes the controls away until the respawn after a delay in real s
    private void EndRun(float delay)
    {
        isOver = true;
        TimeScaleManager.Instance.Request(this, 0f);
        SetPlayerInput(false);
        respawnTime = Time.unscaledTime + delay;
    }

    // switches the player scripts and the crosshair off for game over or a hack and back on after
    public void SetPlayerInput(bool on)
    {
        foreach (Behaviour script in playerScripts) script.enabled = on;
        hud.CrosshairVisible = on;
    }

    // true while every axis of a point is between the world min and max from the settings
    private bool IsInsideWorld(Vector3 point)
    {
        Vector3 min = settings.worldMin;
        Vector3 max = settings.worldMax;
        return point.x >= min.x && point.x <= max.x
            && point.y >= min.y && point.y <= max.y
            && point.z >= min.z && point.z <= max.z;
    }

    // remembers the spot and asks everything in the loaded scenes that can be saved to save itself
    private void SaveCheckpoint(Vector3 position, Quaternion rotation)
    {
        checkpointPosition = position;
        checkpointRotation = rotation;
        savedObjects.Clear();

        // switched off objects count too like taken pickups and a carried guard
        foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (behaviour is ICheckpointState state)
            {
                state.SaveState();
                savedObjects.Add(behaviour);
            }
        }

        // the same checkpoint goes to disk so continue can come back to it
        SaveFile.Write(position, rotation);
    }

    // puts the level and the player back the way they were at the checkpoint
    private void Respawn()
    {
        // a body on the shoulder goes back through its own restore
        playerInteract.ForgetCarried();

        // gadgets and darts thrown since the checkpoint go away because the inventory gets them back
        foreach (ThrownGadget gadget in FindObjectsByType<ThrownGadget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Destroy(gadget.gameObject);
        foreach (Decoy decoy in FindObjectsByType<Decoy>(FindObjectsSortMode.None))
            Destroy(decoy.gameObject);
        foreach (Dart dart in FindObjectsByType<Dart>(FindObjectsSortMode.None))
            Destroy(dart.gameObject);

        foreach (MonoBehaviour behaviour in savedObjects)
        {
            if (behaviour != null) ((ICheckpointState)behaviour).RestoreState();
        }

        player.TeleportTo(checkpointPosition);
        player.transform.rotation = checkpointRotation;
        playerHealth.Restore();

        gameOverScreen.SetActive(false);
        SetPlayerInput(true);
        TimeScaleManager.Instance.Release(this);
        isOver = false;
    }
}