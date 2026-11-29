using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExperienceHUD : MonoBehaviour
{
    [SerializeField] private PlayerExperience player;
    [SerializeField] private RectTransform fill;
    [SerializeField] private TMP_Text label;

    private void OnEnable()
    {
        player.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (player) player.Changed -= Refresh;
    }

    private void Refresh()
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01((float)player.CurrentExperience / player.RequiredExperience), 1f);
        label.text = $"Level {player.Level}    {player.CurrentExperience} / {player.RequiredExperience} XP";
    }
}
