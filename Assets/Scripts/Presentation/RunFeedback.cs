using TMPro;
using UnityEngine;

[DefaultExecutionOrder(300)]
public sealed class RunFeedback : MonoBehaviour
{
    [SerializeField] private GameManager run;
    [SerializeField] private Health player;
    [SerializeField] private ProjectilePool bolts;
    [SerializeField] private OrbitingBlades blades;
    [SerializeField] private ArcanePulse pulse;
    [SerializeField] private ExperienceGemPool gems;
    [SerializeField] private ArenaAudio audioController;
    [SerializeField] private CombatEffects effects;
    [SerializeField] private HitShake shake;
    [SerializeField] private CanvasGroup edge;
    [SerializeField] private TMP_Text levelHeading;

    private enum Kind { Bolt, Impact, Blade, Pulse, Wound, Death, Pickup }
    private struct Notice { public Kind kind; public Vector2 position; public int amount; }
    private readonly Notice[] pending = new Notice[256];
    private int count, hurt;
    private bool stateDirty, selected, newOffer;
    private double levelAt = -10;
    private Color titleColor;

    private void OnEnable()
    {
        if (!run || !run.EnemySpawner || !player || !bolts || !blades || !pulse || !gems ||
            !audioController || !effects || !shake || !edge || !levelHeading)
        {
            Debug.LogWarning("Run feedback is missing a presentation reference.", this);
            enabled = false;
            return;
        }
        titleColor = levelHeading.color;
        run.EnemySpawner.EnemyDamaged += Wound;
        run.EnemySpawner.EnemyKilled += Death;
        player.Damaged += Hurt;
        bolts.Fired += Fire;
        bolts.Impact += Impact;
        blades.Hit += Blade;
        pulse.Activated += Pulse;
        gems.Collected += Pickup;
        run.StateChanged += State;
        run.OfferChanged += Offer;
        run.UpgradeSelected += Choose;
        stateDirty = true;
    }

    private void OnDisable()
    {
        if (run)
        {
            if (run.EnemySpawner)
            {
                run.EnemySpawner.EnemyDamaged -= Wound;
                run.EnemySpawner.EnemyKilled -= Death;
            }
            run.StateChanged -= State;
            run.OfferChanged -= Offer;
            run.UpgradeSelected -= Choose;
        }
        if (player) player.Damaged -= Hurt;
        if (bolts) { bolts.Fired -= Fire; bolts.Impact -= Impact; }
        if (blades) blades.Hit -= Blade;
        if (pulse) pulse.Activated -= Pulse;
        if (gems) gems.Collected -= Pickup;
        count = hurt = 0;
        selected = newOffer = false;
        if (edge) edge.alpha = 0;
        if (shake) shake.Clear();
    }

    // Gameplay callbacks only copy values. Cosmetic capacity and rendering failures cannot interrupt a kill or award.
    private void Add(Kind kind, Vector2 position = default, int amount = 0)
    {
        if (count < pending.Length) pending[count++] = new Notice { kind = kind, position = position, amount = amount };
    }

    private void Wound(Vector2 point, int amount) => Add(Kind.Wound, point, amount);
    private void Death(Vector2 point, int reward) => Add(Kind.Death, point);
    private void Hurt(Vector2 point, int amount) => hurt = Mathf.Max(hurt, amount);
    private void Fire() => Add(Kind.Bolt);
    private void Impact(Vector2 point) => Add(Kind.Impact, point);
    private void Blade(Vector2 point) => Add(Kind.Blade, point);
    private void Pulse() => Add(Kind.Pulse);
    private void Pickup(Vector2 point) => Add(Kind.Pickup, point);
    private void State(GameState value)
    {
        stateDirty = true;
        if (value != GameState.Playing) shake.Clear();
    }
    private void Offer() => newOffer = true;
    private void Choose() => selected = true;

    private void LateUpdate()
    {
        var state = run.State;
        bool ended = state == GameState.Victory || state == GameState.GameOver;
        if (state == GameState.Playing)
            for (int i = 0; i < count; i++) Present(pending[i]);
        count = 0;
        if (hurt > 0)
        {
            audioController.Play(ArenaSound.PlayerHurt);
            edge.alpha = .65f;
            if (state == GameState.Playing) shake.Kick();
            hurt = 0;
        }
        if (selected) audioController.Play(ArenaSound.Choose);
        if (stateDirty)
        {
            audioController.SetState(state);
            if (ended)
            {
                effects.Clear();
                audioController.Play(state == GameState.Victory ? ArenaSound.Victory : ArenaSound.Defeat);
            }
        }
        if ((stateDirty || newOffer) && state == GameState.LevelUp)
        {
            levelAt = Time.unscaledTimeAsDouble;
            audioController.Play(ArenaSound.Level);
        }
        stateDirty = selected = newOffer = false;
        if (levelAt >= 0)
        {
            float t = Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - levelAt) / .32f);
            levelHeading.transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 1f, t);
            levelHeading.color = Color.Lerp(Color.white, titleColor, t);
            if (t >= 1) levelAt = -10;
        }
        if (edge.alpha > 0f) edge.alpha = Mathf.MoveTowards(edge.alpha, 0, 2.8f * Time.unscaledDeltaTime);
    }

    private void Present(Notice item)
    {
        switch (item.kind)
        {
            case Kind.Bolt: audioController.Play(ArenaSound.Bolt); break;
            case Kind.Pulse:
                audioController.Play(ArenaSound.Pulse);
                shake.Kick(.65f);
                break;
            case Kind.Impact: effects.Burst(item.position, new Color32(204,140,255,255), 5, 1.55f); break;
            case Kind.Blade:
                audioController.Play(ArenaSound.Blade);
                effects.Burst(item.position, new Color32(212,239,255,255), 3, 1.9f);
                break;
            case Kind.Wound:
                audioController.Play(ArenaSound.Wound);
                effects.Number(item.position, item.amount);
                break;
            case Kind.Death:
                shake.KickAt(item.position, .28f);
                audioController.Play(ArenaSound.Death);
                effects.Burst(item.position, new Color32(175,120,143,255), 7, 1.45f);
                break;
            case Kind.Pickup:
                audioController.Play(ArenaSound.Pickup);
                effects.Burst(item.position, new Color32(112,252,241,255), 4, 1.1f);
                break;
        }
    }
}
