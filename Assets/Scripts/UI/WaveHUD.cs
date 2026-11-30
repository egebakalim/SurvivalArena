using TMPro;
using UnityEngine;

public sealed class WaveHUD : MonoBehaviour
{
    [SerializeField] private WaveController waves;
    [SerializeField] private TMP_Text label;

    private void OnEnable()
    {
        waves.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => waves.Changed -= Refresh;
    private void Refresh() => label.text = $"Wave {waves.Index + 1} / {waves.Count}";
}
