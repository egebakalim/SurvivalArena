using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class SafeAreaPanel : MonoBehaviour
{
    private RectTransform panel;

    private void Awake()
    {
        panel = GetComponent<RectTransform>();
    }

    private void OnEnable() => FitToScreen();

    private void Update() => FitToScreen();

    private void FitToScreen()
    {
        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        Rect safe = Screen.safeArea;
        if (screenSize.x <= 0 || screenSize.y <= 0 || safe.width <= 0 || safe.height <= 0)
            return;

        // This panel is a direct child of the full-screen overlay canvas.
        Vector2 min = safe.min / screenSize;
        Vector2 max = safe.max / screenSize;
        if (panel.anchorMin == min && panel.anchorMax == max)
            return;

        panel.anchorMin = min;
        panel.anchorMax = max;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
    }
}
