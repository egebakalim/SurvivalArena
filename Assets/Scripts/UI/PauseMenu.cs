using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(250)]
public sealed class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameManager run;
    [SerializeField] private Button pause, resume, restart, confirm, cancel;
    [SerializeField] private GameObject panel, options, confirmation;

    private void OnEnable()
    {
        run.StateChanged += Show;

        pause.onClick.AddListener(run.Pause);
        resume.onClick.AddListener(StartOrResume);
        restart.onClick.AddListener(Ask);
        confirm.onClick.AddListener(Confirm);
        cancel.onClick.AddListener(Back);

        Show(run.State);
    }

    private void OnDisable()
    {
        run.StateChanged -= Show;

        pause.onClick.RemoveListener(run.Pause);
        resume.onClick.RemoveListener(StartOrResume);
        restart.onClick.RemoveListener(Ask);
        confirm.onClick.RemoveListener(Confirm);
        cancel.onClick.RemoveListener(Back);
    }

    private void StartOrResume()
    {
        if (run.State == GameState.MainMenu)
            run.StartRun();
        else if (run.State == GameState.Paused)
            run.Resume();
    }

    private void LateUpdate()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true)
            return;

        if (run.State == GameState.Playing)
            run.Pause();
        else if (run.State == GameState.Paused)
        {
            if (confirmation.activeSelf)
                Back();
            else
                run.Resume();
        }
    }

    private void Show(GameState state)
    {
        bool mainMenu = state == GameState.MainMenu;
        bool paused = state == GameState.Paused;

        pause.gameObject.SetActive(state == GameState.Playing);
        panel.SetActive(paused);
        mainMenuPanel.SetActive(mainMenu);

        resume.interactable = mainMenu || paused;
        restart.interactable = paused;

        var resumeLabel =
            resume.GetComponentInChildren<TMP_Text>(true);

        if (resumeLabel != null)
            resumeLabel.text = mainMenu
                ? "Start Game"
                : "Continue Run";

        var restartLabel =
            restart.GetComponentInChildren<TMP_Text>(true);

        if (restartLabel != null)
            restartLabel.text = "Start Over";

        Back();
    }

    private void Ask()
    {
        if (run.State != GameState.Paused)
            return;

        options.SetActive(false);
        confirmation.SetActive(true);
    }

    private void Confirm()
    {
        if (run.State == GameState.Paused &&
            confirmation.activeInHierarchy)
            run.Restart();
    }

    private void Back()
    {
        confirmation.SetActive(false);
        options.SetActive(true);
    }
}