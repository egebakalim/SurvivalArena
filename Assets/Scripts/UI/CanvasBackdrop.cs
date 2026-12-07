using UnityEngine;

// A modal's controls can stay inside the safe area while its background covers the Canvas.
[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
public sealed class CanvasBackdrop : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRect;
    private RectTransform rect;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake() => rect = (RectTransform)transform;
    private void OnEnable() => FitToCanvas();
    private void LateUpdate() => FitToCanvas();

    public void FitToCanvas()
    {
        if (!canvasRect) return;
        if (!rect) rect = (RectTransform)transform;
        canvasRect.GetWorldCorners(corners);
        var parent = rect.parent;
        Vector3 min = parent.InverseTransformPoint(corners[0]);
        Vector3 max = parent.InverseTransformPoint(corners[2]);
        rect.localPosition = (min + max) * .5f;
        rect.sizeDelta = new Vector2(max.x - min.x, max.y - min.y);
    }
}
