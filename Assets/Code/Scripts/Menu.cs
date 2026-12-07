using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Menu : MonoBehaviour
{
    public static Menu main;

    // Whether the game is currently paused.
    public static bool IsPaused { get; private set; }

    // UI references resolved by name in Awake.
    private Button pauseButton;
    private GameObject menuBackdrop;
    private GameObject pausePanel;
    private Button resumeButton;
    private Button restartButton;
    private Button quitButton;

    // Registers this object as the main menu controller and wires all listeners.
    private void Awake()
    {
        main = this;
        ResolveSceneReferences();
        WireListeners();
    }

    // Resolves UI references by GameObject name in the scene hierarchy.
    // Uses transform.root to reach the Canvas, so inactive objects are found too.
    private void ResolveSceneReferences()
    {
        // Pause button: sibling of this panel under Canvas
        GameObject pauseButtonObj = GameObject.Find("Menu Toggle");
        if (pauseButtonObj != null)
            pauseButton = pauseButtonObj.GetComponent<Button>();

        // GameObject.Find skips inactive objects; search under Canvas root instead.
        Transform canvasRoot = transform.root;
        menuBackdrop = canvasRoot.Find("Menu Backdrop")?.gameObject;
        pausePanel   = canvasRoot.Find("Pause Panel")?.gameObject;

        if (pausePanel != null)
        {
            Transform resume  = pausePanel.transform.Find("Resume");
            Transform restart = pausePanel.transform.Find("Restart");
            Transform quit    = pausePanel.transform.Find("Quit");

            if (resume  != null) resumeButton  = resume.GetComponent<Button>();
            if (restart != null) restartButton = restart.GetComponent<Button>();
            if (quit    != null) quitButton    = quit.GetComponent<Button>();
        }
    }

    // Wires OnClick listeners in code so no manual Inspector wiring is needed.
    private void WireListeners()
    {
        if (pauseButton  != null) pauseButton.onClick.AddListener(OpenMenu);
        if (resumeButton  != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (quitButton    != null) quitButton.onClick.AddListener(Quit);
    }

    // Pauses the game and shows the pause panel; closes any open plot panel first.
    public void OpenMenu()
    {
        if (PlotSelectionManager.main != null)
            PlotSelectionManager.main.Deselect();

        Debug.Log("Opening menu...");
        IsPaused = true;
        Time.timeScale = 0f;

        if (menuBackdrop != null) menuBackdrop.SetActive(true);
        if (pausePanel   != null) pausePanel.SetActive(true);
    }

    // Resumes the game and hides the pause panel.
    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel   != null) pausePanel.SetActive(false);
        if (menuBackdrop != null) menuBackdrop.SetActive(false);
    }

    // Resets pause state and reloads the current scene.
    public void Restart()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Placeholder — no behaviour for now.
    public void Quit() { }
}
