using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class GameManager : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float survivalDuration = 300f;
    [SerializeField] private PlayerDeath player;
    [SerializeField] private EnemySpawner spawner;
    [SerializeField] private EnemyPool enemies;
    [SerializeField] private ProjectilePool projectiles;

    private Health playerHealth;
    private double startedAt;
    private bool ownsFreeze;
    private bool restarting;

    public GameState State { get; private set; } = GameState.Initializing;
    public float ElapsedTime { get; private set; }
    public float RemainingTime => Mathf.Max(0f, survivalDuration - ElapsedTime);
    public int Kills { get; private set; }
    public event Action<GameState> StateChanged;
    public event Action<int> KillsChanged;
    public event Action<int> SecondChanged;

    private void Start()
    {
        if (!player || !player.TryGetComponent(out playerHealth) || !spawner || !spawner.enabled ||
            !enemies || !enemies.enabled || !projectiles || !projectiles.enabled)
        {
            Debug.LogError("GameManager needs the configured player, spawner and both pools.", this);
            enabled = false;
            return;
        }
        Time.timeScale = 1f;
        playerHealth.Died += OnPlayerDied;
        enemies.EnemyKilled += OnEnemyKilled;
        startedAt = Time.timeAsDouble;
        State = GameState.Playing;
        StateChanged?.Invoke(State);
        if (!playerHealth.IsAlive) OnPlayerDied();
    }

    private void OnEnemyKilled(Vector2 position, int experienceReward)
    {
        if (State != GameState.Playing) return;
        Kills++;
        KillsChanged?.Invoke(Kills);
    }

    private void LateUpdate()
    {
        if (State != GameState.Playing) return;
        UpdateClock();
        // Contact damage runs during physics. A lethal hit wins the deadline frame
        // before victory is evaluated here; a committed result is immutable.
        if (!playerHealth.IsAlive) Finish(GameState.GameOver);
        else if (RemainingTime <= 0f) Finish(GameState.Victory);
    }

    private void UpdateClock()
    {
        int previous = Mathf.FloorToInt(ElapsedTime);
        ElapsedTime = Mathf.Clamp((float)(Time.timeAsDouble - startedAt), ElapsedTime, survivalDuration);
        int second = Mathf.FloorToInt(ElapsedTime);
        if (second != previous) SecondChanged?.Invoke(second);
    }

    private void OnPlayerDied()
    {
        if (State != GameState.Playing) return;
        UpdateClock();
        Finish(GameState.GameOver);
    }

    private void Finish(GameState result)
    {
        if (State != GameState.Playing) return;
        State = result;
        ownsFreeze = true;
        Time.timeScale = 0f;
        player.StopPlayer();
        playerHealth.enabled = false;
        foreach (var weapon in player.GetComponentsInChildren<AutoWeapon>()) weapon.enabled = false;
        spawner.enabled = false;
        enemies.enabled = false;
        projectiles.enabled = false;
        // Also reject direct damage calls (including Editor test commands) while frozen.
        foreach (var health in enemies.GetComponentsInChildren<Health>()) health.enabled = false;
        StateChanged?.Invoke(State);
    }

    public void Restart()
    {
        if (restarting || (State != GameState.GameOver && State != GameState.Victory)) return;
        restarting = true;
        RestoreTime();
        SceneManager.LoadScene(gameObject.scene.path, LoadSceneMode.Single);
    }

    private void RestoreTime()
    {
        if (!ownsFreeze) return;
        ownsFreeze = false;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (playerHealth) playerHealth.Died -= OnPlayerDied;
        if (enemies) enemies.EnemyKilled -= OnEnemyKilled;
        RestoreTime();
    }
}
