using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(Rigidbody2D), typeof(SpriteRenderer))]
public sealed class CharacterAnimation : MonoBehaviour
{
    private static readonly int Walking = Animator.StringToHash("Walking");
    private Rigidbody2D body;
    private SpriteRenderer visual;
    private Animator animator;
    private bool walking, facingLeft;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        visual = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        // Each pooled life starts with the controller's default idle state and faces right.
        facingLeft = walking = false;
        visual.flipX = false;
        animator.SetBool(Walking, false);
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return;
        Vector2 velocity = body.linearVelocity;
        if (Mathf.Abs(velocity.x) > .02f && facingLeft != (velocity.x < 0))
        {
            facingLeft = velocity.x < 0;
            visual.flipX = facingLeft;
        }
        bool moving = velocity.sqrMagnitude > .0025f;
        if (moving == walking) return;
        walking = moving;
        animator.SetBool(Walking, moving);
    }
}
