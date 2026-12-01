using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public sealed class HitShake : MonoBehaviour
{
    [SerializeField] private ArenaBounds arena;
    private Camera view;
    private double started = -10;
    private bool shifted;

    private void Awake() => view = GetComponent<Camera>();
    public void Kick() => started = Time.timeAsDouble;

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Begin;
        RenderPipelineManager.endCameraRendering += End;
    }

    private void Begin(ScriptableRenderContext context, Camera camera)
    {
        if (camera != view || !arena || Time.timeScale <= 0) return;
        float t = (float)(Time.timeAsDouble - started) / .16f;
        if (t >= 1 || t < 0) return;
        Vector2 offset = new Vector2(Mathf.Sin(t * 24f), Mathf.Sin(t * 33f)) * (.075f * (1f-t));
        Vector2 center = view.transform.position;
        var limits = arena.CenterLimits(new Vector2(view.orthographicSize * view.aspect, view.orthographicSize));
        var end = center + offset;
        offset = new Vector2(Mathf.Clamp(end.x, limits.xMin, limits.xMax), Mathf.Clamp(end.y, limits.yMin, limits.yMax)) - center;
        // Only the render matrix moves. CameraFollow and the spawner always read the stable transform.
        view.worldToCameraMatrix *= Matrix4x4.Translate(-(Vector3)offset);
        shifted = true;
    }

    private void End(ScriptableRenderContext context, Camera camera)
    {
        if (camera != view || !shifted) return;
        view.ResetWorldToCameraMatrix();
        shifted = false;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Begin;
        RenderPipelineManager.endCameraRendering -= End;
        if (shifted && view) view.ResetWorldToCameraMatrix();
        shifted = false;
    }
}
