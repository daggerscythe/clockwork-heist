using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// the title screen with new game continue settings notes and quit
public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel; // opens on top of the main buttons
    [SerializeField] private GameObject notesPanel; // opens on top of the main buttons like the settings
    [SerializeField] private string firstScene = "TestRoom"; // scene the new game button loads
    [SerializeField] private Button continueButton; // greyed out with its canvas group while there is no saved game
    [SerializeField] private GameObject confirmPanel; // asks before a new game throws a saved game away
    [SerializeField] private string backdropScene = "MenuVault"; // scene loaded behind the buttons with the slow circle around the giant roll or empty for none

    private const float GreyedAlpha = 0.4f; // how see through the continue button is with nothing to continue

    // free cursor every layer hidden continue only lit when there is a saved game and the vault behind the buttons
    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        settingsPanel.SetActive(false);
        notesPanel.SetActive(false);
        confirmPanel.SetActive(false);
        continueButton.interactable = SaveFile.Exists;
        continueButton.GetComponent<CanvasGroup>().alpha = SaveFile.Exists ? 1f : GreyedAlpha;

        // the vault loads behind the buttons and its lighting takes over once it is in
        if (backdropScene == "") return;
        SceneManager.LoadSceneAsync(backdropScene, LoadSceneMode.Additive).completed += _ => SceneManager.SetActiveScene(SceneManager.GetSceneByName(backdropScene));
    }

    // esc closes whichever layer is open
    private void Update()
    {
        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (settingsPanel.activeSelf) CloseSettings();
        else if (notesPanel.activeSelf) notesPanel.SetActive(false);
        else if (confirmPanel.activeSelf) confirmPanel.SetActive(false);
    }

    // the new game button asks first when a saved game would be lost
    public void Play()
    {
        if (SaveFile.Exists) confirmPanel.SetActive(true);
        else StartNewGame();
    }

    // starts over on the first floor with nothing carried no save and the tutorial on
    public void StartNewGame()
    {
        GameOptions.SetTutorialOff(false);
        RunState.Clear();
        SaveFile.Delete();
        SceneManager.LoadScene(firstScene);
    }

    // the back button on the new game question
    public void CloseConfirm()
    {
        confirmPanel.SetActive(false);
    }

    // the continue button loads the floor of the last checkpoint which puts everything back the way it was
    public void Continue()
    {
        if (!SaveFile.Exists) return;
        GameOptions.SetTutorialOff(false);
        SceneManager.LoadScene(SaveFile.StartContinue());
    }

    // the settings button
    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    // the back button
    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
    }

    // the notes button
    public void OpenNotes()
    {
        notesPanel.SetActive(true);
    }

    // the quit button which only works in a build
    public void Quit()
    {
        Application.Quit();
    }
}