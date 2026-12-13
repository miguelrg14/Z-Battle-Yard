using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    GameControls playerInput;
    CameraController cameraController;
    PlayerStats stats = null;
    [SerializeField] MusicManager musicManager;
    [SerializeField] UI_AudioManager ui_AudioManager;

    GameObject playerObject;

    bool isPaused = false;

    [SerializeField] GameObject hudCanvas = null;
    [SerializeField] GameObject pauseCanvas = null;
    [SerializeField] GameObject pauseButtonsCanvas = null;
    [SerializeField] GameObject optionsCanvas = null;
    [SerializeField] GameObject endCanvas = null;
    [SerializeField] GameObject loadingScreenPanel;

    void Awake()    => GetReferences();
    void Start()    => InitializeVariables();

    public void ActivateIngameMenu()
    {
        if (!stats.IsDead())
        {
            if (!isPaused)
            {
                SetActivePause(true);
                Time.timeScale = 0f;
                cameraController.Locked = true;
            }
            else if (isPaused)
            {
                SetActivePause(false);
                Time.timeScale = 1f;
                cameraController.Locked = false;
            }
        }
    }

    public void ActivateGame()
    {
        SetActivePause(false);
        Time.timeScale = 1f;
        cameraController.Locked = false;
    }

    void SmoothlyChangeTime(float initialTime, float finalTime)
    {
        Time.timeScale = Mathf.Lerp(initialTime, finalTime, Time.smoothDeltaTime);
    }

    public void SetActiveHud(bool state)    // Playing game
    {
        hudCanvas.SetActive(state);
        endCanvas.SetActive(!state);
        optionsCanvas.SetActive(!state);

        if (!stats.IsDead())        pauseCanvas.SetActive(!state);
    }

    public void SetActivePause(bool state)  // Pausing ingame
    {
        hudCanvas.SetActive(!state);
        pauseCanvas.SetActive(state);
        pauseButtonsCanvas.SetActive(state);
        optionsCanvas.SetActive(!state);

        if (state)  cameraController.UnlockCursor();
        else        cameraController.LockCursor();

        isPaused = state;
        ui_AudioManager.Play_EnterMenu_Sound();
        musicManager.LowPassFilter_SetActive(state); // Audio music plug effect
    }
    public void SetActiveOptionsMenu(bool state)  // Pausing ingame
    {
        pauseButtonsCanvas.SetActive(false);
        optionsCanvas.SetActive(true);
    }

    public bool GameIsPaused() => isPaused;
    public void Restart()
    {
        pauseCanvas.SetActive(false);
        loadingScreenPanel.SetActive(true);
        GameInput.For(this).Disable();      // No input to this match while the next one loads
        playerObject.SetActive(false);
        SceneManager.LoadSceneAsync(gameObject.scene.name);   // This level again
        Time.timeScale = 1f;
        playerObject.SetActive(true);
    }
    public void MainMenu()
    {
        pauseCanvas.SetActive(false);
        loadingScreenPanel.SetActive(true);
        GameInput.For(this).Disable();
        playerObject.SetActive(false);
        SceneManager.LoadSceneAsync(SceneNames.MainMenu);
        Time.timeScale = 1f;
        playerObject.SetActive(true);
    }
    public void Quit() => Application.Quit();

    void GetReferences()
    {
        stats = GetComponent<PlayerStats>();
        cameraController = GetComponent<CameraController>();
    }
    void InitializeVariables()
    {
        playerInput = GameInput.For(this); // Initialize Player input to use new input system
        playerInput.OnFoot.Menu.performed += e => ActivateIngameMenu();   // Pause menu

        playerObject = gameObject;
        SetActiveHud(true);
    }
}
