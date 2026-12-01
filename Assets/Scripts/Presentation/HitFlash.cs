using UnityEngine;

[RequireComponent(typeof(Health), typeof(SpriteRenderer))]
[DisallowMultipleComponent]
public sealed class HitFlash : MonoBehaviour
{
    private SpriteRenderer visual;
    private Health health;
    private Color resting;
    private float remaining;

    private void Awake()
    {
        visual = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        resting = visual.color;
        health.Damaged += Flash;
    }

    private void Flash(Vector2 position, int amount)
    {
        if (!isActiveAndEnabled || !health.IsAlive) return;
        if (remaining <= 0f) resting = visual.color;
        remaining = .095f;
        visual.color = new Color(1f, .48f, .46f, resting.a);
    }

    private void Update()
    {
        if (remaining <= 0) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0) visual.color = resting;
    }

    private void OnDisable()
    {
        health.Damaged -= Flash;
        if (remaining > 0) visual.color = resting;
        remaining = 0;
    }
}
