using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public sealed class HitShake : MonoBehaviour
{
    [SerializeField] private ArenaBounds arena;
    [SerializeField, Range(0f, .3f)] private float maximumDisplacement = .12f;
    [SerializeField, Min(.01f)] private float duration = .16f;
    [SerializeField, Min(0f)] private float lightImpactCooldown = .12f;
    private Camera view;
    private float strength;
    private double nextLightImpact;
    private double started = -10;
    private bool shifted;

    private void Awake() => view = GetComponent<Camera>();
    public void Kick(float intensity = 1f)
    {
        if (!isActiveAndEnabled || Time.timeScale <= 0f || !float.IsFinite(intensity)) return;
        intensity = Mathf.Clamp01(intensity);
        if (intensity <= 0f) return;
        double now = Time.timeAsDouble;
        float remaining = strength * Mathf.Clamp01(1f - (float)(now - started) / duration);
        // Minor hits cannot continually restart a stronger shake or accumulate displacement.
        if (intensity < 1f && (intensity < remaining || (now < nextLightImpact && intensity <= strength))) return;
        strength = Mathf.Max(intensity, remaining);
        started = now;
        nextLightImpact = now + lightImpactCooldown;
    }

    public void KickAt(Vector2 position, float intensity)
    {
        Vector3 point = view.WorldToViewportPoint(position);
        if (point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1)
            Kick(intensity);
    }

    public void Clear()
    {
        strength = 0f;
        started = -10;
        nextLightImpact = 0;
        if (shifted && view) view.ResetWorldToCameraMatrix();
        shifted = false;
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Begin;
        RenderPipelineManager.endCameraRendering += End;
    }

    private void Begin(ScriptableRenderContext context, Camera camera)
    {
        if (camera != view || !arena || strength <= 0f || Time.timeScale <= 0) return;
        float t = (float)(Time.timeAsDouble - started) / duration;
        if (t >= 1 || t < 0) return;
        Vector2 offset = new Vector2(Mathf.Sin(t * 24f), Mathf.Cos(t * 33f)) *
            (maximumDisplacement * strength * (1f - t) * .7071068f);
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
        Clear();
    }
}
