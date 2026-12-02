using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;

// The UI module owns pointer capture. Only the finger that pressed this region can steer.
public sealed class FloatingJoystick : OnScreenControl, IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IInitializePotentialDragHandler, ICanvasRaycastFilter
{
    [SerializeField] private RectTransform plate;
    [SerializeField] private RectTransform thumb;
    [SerializeField] private string binding = "<Gamepad>/leftStick";
    private const float Travel = 70f;
    private int? owner;
    private Vector2 origin;
    private RectTransform Region => (RectTransform)transform;
    protected override string controlPathInternal { get => binding; set => binding = value; }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera)
    {
        if (!plate || !RectTransformUtility.ScreenPointToLocalPointInRectangle(Region, screenPoint, camera, out var p))
            return false;
        var bounds = Region.rect;
        Vector2 inset = plate.rect.size * .5f + Vector2.one * 8f;
        return p.x >= bounds.xMin + inset.x && p.x <= bounds.xMax - inset.x &&
               p.y >= bounds.yMin + inset.y && p.y <= bounds.yMax - inset.y;
    }

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    public void OnPointerDown(PointerEventData e)
    {
        if (owner.HasValue || e.button != PointerEventData.InputButton.Left ||
            !IsRaycastLocationValid(e.position, e.pressEventCamera)) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Region, e.position, e.pressEventCamera, out origin);
        owner = e.pointerId;
        plate.localPosition = origin;
        thumb.anchoredPosition = Vector2.zero;
        plate.gameObject.SetActive(true);
    }

    public void OnDrag(PointerEventData e)
    {
        if (owner != e.pointerId ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(Region, e.position, e.pressEventCamera, out var p)) return;
        Vector2 delta = Vector2.ClampMagnitude(p - origin, Travel);
        thumb.anchoredPosition = delta;
        SendValueToControl(delta / Travel);
    }

    public void OnPointerUp(PointerEventData e) { if (owner == e.pointerId) ResetStick(); }
    private void OnApplicationFocus(bool focused) { if (!focused) ResetStick(); }
    private void OnApplicationPause(bool paused) { if (paused) ResetStick(); }

    private void ResetStick()
    {
        if (owner.HasValue) SendValueToControl(Vector2.zero);
        owner = null;
        if (thumb) thumb.anchoredPosition = Vector2.zero;
        if (plate) plate.gameObject.SetActive(false);
    }

    protected override void OnDisable()
    {
        ResetStick();
        base.OnDisable();
    }
}
