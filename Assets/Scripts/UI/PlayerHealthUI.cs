using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PlayerHealthUI : MonoBehaviour
{
    [SerializeField] private Health playerHealth;
    [SerializeField] private RectTransform fill;
    [SerializeField] private Text label;

    private void OnEnable()
    {
        if (!playerHealth || !fill || !label)
        {
            Debug.LogError("Assign player health, fill and label to the health HUD.", this);
            enabled = false;
            return;
        }

        playerHealth.Changed += Refresh;
        Refresh(playerHealth.CurrentHealth, playerHealth.MaximumHealth);
    }

    private void OnDisable()
    {
        if (playerHealth) playerHealth.Changed -= Refresh;
    }

    private void Refresh(int current, int maximum)
    {
        fill.anchorMax = new Vector2((float)current / maximum, 1f);
        label.text = $"{current} / {maximum}";
    }
}
