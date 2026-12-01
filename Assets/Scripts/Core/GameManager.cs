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
    [SerializeField] private ProjectilePool projectiles;

    [SerializeField] private PlayerUpgrades upgrades;
    private float playingScale;
    private Health playerHealth;
    private double startedAt;
    private bool ownsFreeze;
    private bool restarting;

    public EnemySpawner EnemySpawner => spawner;
    public GameState State { get; private set; } = GameState.Initializing;
    public float ElapsedTime { get; private set; }
    public float RemainingTime => Mathf.Max(0f, survivalDuration - ElapsedTime);
    public int Kills { get; private set; }
    public event Action<GameState> StateChanged;
    public event Action OfferChanged;
    public event Action UpgradeSelected;
    public event Action<int> KillsChanged;
    public event Action<int> SecondChanged;

    private void Start()
    {
        if (!upgrades || !player || !player.TryGetComponent(out playerHealth) || !spawner || !spawner.enabled ||
            !projectiles || !projectiles.enabled)
        {
            Debug.LogError("GameManager needs the configured upgrades, player, enemy spawner and projectile pool.", this);
            enabled = false;
            return;
        }
        Time.timeScale = 1f;
        playerHealth.Died += OnPlayerDied;
        spawner.EnemyKilled += OnEnemyKilled;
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
        else if (upgrades.Experience.PendingSelections > 0 && upgrades.PrepareOffer())
        {
            playingScale = Time.timeScale;
            ownsFreeze = true;
            Time.timeScale = 0f;
            State = GameState.LevelUp;
            StateChanged?.Invoke(State);
        }
    }

    public bool TrySelectUpgrade(UpgradeDefinition upgrade, int offerVersion)
    {
        if (State != GameState.LevelUp || !upgrades.TryApply(upgrade, offerVersion)) return false;
        if (upgrades.PrepareOffer()) OfferChanged?.Invoke();
        else
        {
            ownsFreeze = false;
            Time.timeScale = playingScale;
            State = GameState.Playing;
            StateChanged?.Invoke(State);
        }
        UpgradeSelected?.Invoke();
        return true;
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
        if (State != GameState.Playing && State != GameState.LevelUp) return;
        UpdateClock();
        Finish(GameState.GameOver);
    }

    private void Finish(GameState result)
    {
        if (State != GameState.Playing && State != GameState.LevelUp) return;
        State = result;
        ownsFreeze = true;
        Time.timeScale = 0f;
        player.StopPlayer();
        playerHealth.enabled = false;
        foreach (var weapon in player.GetComponentsInChildren<AutoWeapon>()) weapon.enabled = false;
        spawner.StopEnemies();
        projectiles.enabled = false;
        StateChanged?.Invoke(State);
    }

#if UNITY_EDITOR
    public void AdvanceClockForTesting(float elapsed)
    {
        if (State == GameState.Playing && elapsed > ElapsedTime) startedAt = Time.timeAsDouble - elapsed;
    }
#endif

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
        if (spawner) spawner.EnemyKilled -= OnEnemyKilled;
        RestoreTime();
    }
}
