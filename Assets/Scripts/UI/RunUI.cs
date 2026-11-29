using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RunUI : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private TMP_Text timer;
    [SerializeField] private TMP_Text kills;
    [SerializeField] private GameObject joystick;
    [SerializeField] private GameObject results;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text summary;
    [SerializeField] private Button playAgain;

    private void OnEnable()
    {
        manager.StateChanged += ShowState;
        manager.SecondChanged += ShowTime;
        manager.KillsChanged += ShowKills;
        playAgain.onClick.AddListener(manager.Restart);
        ShowTime(Mathf.FloorToInt(manager.ElapsedTime));
        ShowKills(manager.Kills);
        ShowState(manager.State);
    }

    private void OnDisable()
    {
        if (!manager) return;
        manager.StateChanged -= ShowState;
        manager.SecondChanged -= ShowTime;
        manager.KillsChanged -= ShowKills;
        playAgain.onClick.RemoveListener(manager.Restart);
    }

    private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
    private void ShowTime(int second) => timer.text = FormatTime(second);
    private void ShowKills(int value) => kills.text = $"Kills: {value}";

    private void ShowState(GameState state)
    {
        bool ended = state == GameState.GameOver || state == GameState.Victory;
        joystick.SetActive(state == GameState.Playing);
        results.SetActive(ended);
        if (!ended) return;
        title.text = state == GameState.Victory ? "VICTORY" : "GAME OVER";
        summary.text = $"Survival time  {FormatTime(Mathf.FloorToInt(manager.ElapsedTime))}\nEnemies defeated  {manager.Kills}";
    }
}
