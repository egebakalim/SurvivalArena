using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArenaBounds : MonoBehaviour
{
    public const int SideLength = 80;

    // Axis-aligned playable space. The editor places the wall faces on these edges.
    public Rect WorldRect => new Rect((Vector2)transform.position - Vector2.one * (SideLength * 0.5f),
        Vector2.one * SideLength);

    // An entity with these half-extents can be centered anywhere in this rectangle.
    public Rect CenterLimits(Vector2 halfExtents)
    {
        Rect area = WorldRect;
        Vector2 inset = Vector2.Min(Vector2.Max(halfExtents, Vector2.zero), area.size * 0.5f);
        return Rect.MinMaxRect(area.xMin + inset.x, area.yMin + inset.y,
            area.xMax - inset.x, area.yMax - inset.y);
    }
}
