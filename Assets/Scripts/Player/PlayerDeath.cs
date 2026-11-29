using UnityEngine;

[RequireComponent(typeof(Health), typeof(PlayerMovement), typeof(PlayerInputReader))]
[DisallowMultipleComponent]
public sealed class PlayerDeath : MonoBehaviour
{
    private Health health;

    private void Awake() => health = GetComponent<Health>();

    private void OnEnable()
    {
        health.Died += StopPlayer;
        if (!health.IsAlive) StopPlayer();
    }

    private void OnDisable() => health.Died -= StopPlayer;

    private void StopPlayer()
    {
        GetComponent<PlayerInputReader>().enabled = false;
        GetComponent<PlayerMovement>().enabled = false;
        // Movement clears velocity on disable. Remove the dead body from contact resolution
        // so pursuing enemies cannot push it or the following camera.
        var body = GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
    }
}
