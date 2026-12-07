using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LevelUpUI : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private PlayerUpgrades upgrades;
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text level;
    [SerializeField] private Button[] buttons;
    [SerializeField] private TMP_Text[] labels;

    [SerializeField] private PanelEntrance entrance;

    private int shownVersion;
    private UnityAction[] clicks;
    private double acceptAfter;

    private void Awake()
    {
        clicks = new UnityAction[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            clicks[i] = () => Select(index);
        }
    }

    private void OnEnable()
    {
        manager.StateChanged += ShowState;
        manager.OfferChanged += ShowOffer;
        for (int i = 0; i < buttons.Length; i++) buttons[i].onClick.AddListener(clicks[i]);
        ShowState(manager.State);
    }

    private void OnDisable()
    {
        manager.StateChanged -= ShowState;
        manager.OfferChanged -= ShowOffer;
        for (int i = 0; i < buttons.Length; i++) buttons[i].onClick.RemoveListener(clicks[i]);
    }

    private void ShowState(GameState state)
    {
        panel.SetActive(state == GameState.LevelUp);
        if (panel.activeSelf) ShowOffer();
    }

    private void ShowOffer()
    {
        if (entrance) entrance.Play();
        shownVersion = upgrades.OfferVersion;
        level.text = $"Level {upgrades.Experience.Level}";
        // Ignore a lingering tap or double-click as a fresh set of cards appears.
        acceptAfter = Time.unscaledTimeAsDouble + .35;
        for (int i = 0; i < buttons.Length; i++)
        {
            bool available = i < upgrades.Choices.Count;
            buttons[i].gameObject.SetActive(available);
            buttons[i].interactable = false;
            if (!available) continue;
            var choice = upgrades.Choices[i];
            int rank = upgrades.Rank(choice);
            string progress = choice.Type switch
            {
                UpgradeType.UnlockWeapon => "Unlock at level 1",
                UpgradeType.ImproveWeapon => $"Weapon level {upgrades.WeaponLevel(choice.Weapon)} → {upgrades.WeaponLevel(choice.Weapon) + 1}",
                _ => $"Rank {rank} → {rank + 1} / {choice.MaximumRank}"
            };
            labels[i].text = $"<b>{choice.DisplayName}</b>\n{choice.Description}\n{progress}";
        }
    }

    private void Update()
    {
        if (!panel.activeSelf || (entrance && entrance.IsPlaying) || acceptAfter < 0 || Time.unscaledTimeAsDouble < acceptAfter) return;
        acceptAfter = -1;
        for (int i = 0; i < upgrades.Choices.Count; i++) buttons[i].interactable = true;
    }

    private void Select(int index)
    {
        if (!panel.activeSelf || !buttons[index].interactable || index >= upgrades.Choices.Count) return;
        var choice = upgrades.Choices[index];
        foreach (var button in buttons) button.interactable = false;
        manager.TrySelectUpgrade(choice, shownVersion);
    }
}
