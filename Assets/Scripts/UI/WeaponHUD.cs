using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class WeaponHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private WeaponInventory inventory;
    [SerializeField] private GameManager run;

    private void OnEnable()
    {
        inventory.Changed += Refresh;
        run.StateChanged += ShowState;
        Refresh();
        ShowState(run.State);
    }

    private void OnDisable()
    {
        inventory.Changed -= Refresh;
        run.StateChanged -= ShowState;
    }

    private void ShowState(GameState state) => label.enabled = state == GameState.Playing;

    private void Refresh()
    {
        string text = $"Bolt Lv.{inventory.Level(WeaponKind.MagicBolt)}";
        int blades = inventory.Level(WeaponKind.OrbitingBlades);
        int pulse = inventory.Level(WeaponKind.ArcanePulse);
        if (blades > 0) text += $"    Blades Lv.{blades}";
        if (pulse > 0) text += $"    Pulse Lv.{pulse}";
        label.text = text;
    }
}
