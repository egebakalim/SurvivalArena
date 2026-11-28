using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField] private PlayerInputReader inputReader;
    [SerializeField, Min(0f)] private float movementSpeed = 5f;

    private Rigidbody2D body;

    private void Reset()
    {
        inputReader = GetComponent<PlayerInputReader>();
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (inputReader == null)
        {
            Debug.LogError("Assign a PlayerInputReader to PlayerMovement.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        body.linearVelocity = inputReader.Movement * movementSpeed;
    }

    private void OnDisable()
    {
        if (body != null)
            body.linearVelocity = Vector2.zero;
    }
}
