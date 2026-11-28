using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public sealed class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private ArenaBounds arena;
    [SerializeField, Min(0f)] private float smoothingTime = 0.15f;
    [SerializeField, Min(0.01f)] private float preferredOrthographicSize = 7f;

    private Camera view;
    private Vector3 velocity;

    private void Awake() => view = GetComponent<Camera>();

    private void OnEnable()
    {
        if (player == null || arena == null)
        {
            Debug.LogError("Assign the player and arena to CameraFollow.", this);
            enabled = false;
            return;
        }

        view.orthographic = true;
        velocity = Vector3.zero;
        transform.position = Constrain(player.position, UpdateViewLimits());
    }

    private void LateUpdate()
    {
        Rect limits = UpdateViewLimits();
        Vector3 target = Constrain(player.position, limits);
        Vector3 position = transform.position;
        if (Time.deltaTime > 0f)
            position = Vector3.SmoothDamp(position, target, ref velocity, smoothingTime);

        // A viewport resize can put even the current camera position outside the new limits.
        transform.position = Constrain(position, limits);
    }

    private Rect UpdateViewLimits()
    {
        Rect area = arena.WorldRect;
        float aspect = Mathf.Max(view.aspect, 0.001f);
        // Zoom in only as far as necessary if the preferred view cannot fit the arena.
        float height = Mathf.Min(preferredOrthographicSize,
            Mathf.Min(area.height, area.width / aspect) * 0.5f);
        if (view.orthographicSize != height)
            view.orthographicSize = height;
        return arena.CenterLimits(new Vector2(height * aspect, height));
    }

    private static Vector3 Constrain(Vector3 position, Rect limits) =>
        new Vector3(Mathf.Clamp(position.x, limits.xMin, limits.xMax),
            Mathf.Clamp(position.y, limits.yMin, limits.yMax), -10f);
}
