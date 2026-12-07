using UnityEngine;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
[DisallowMultipleComponent]
public sealed class PanelEntrance : MonoBehaviour
{
    [SerializeField, Min(.01f)] private float duration = .3f;
    [SerializeField, Min(0f)] private float slideDistance = 100f;
    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 restingPosition;
    private double started;
    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        restingPosition = rect.anchoredPosition;
    }

    private void OnEnable() => Play();

    public void Play()
    {
        if (!isActiveAndEnabled) return;
        started = Time.unscaledTimeAsDouble;
        IsPlaying = true;
        group.interactable = false;
        Apply(0f);
    }

    private void Update()
    {
        if (!IsPlaying) return;
        float t = Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - started) / duration);
        // Cubic ease-out arrives quickly and settles smoothly at the authored layout.
        Apply(1f - Mathf.Pow(1f - t, 3f));
        if (t < 1f) return;
        IsPlaying = false;
        group.interactable = true;
    }

    private void Apply(float progress)
    {
        rect.anchoredPosition = restingPosition + Vector2.down * (slideDistance * (1f - progress));
        group.alpha = progress;
    }

    private void OnDisable()
    {
        IsPlaying = false;
        if (!rect) return;
        Apply(1f);
        group.interactable = true;
    }
}
