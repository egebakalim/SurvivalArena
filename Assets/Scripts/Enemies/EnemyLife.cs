using UnityEngine;

[RequireComponent(typeof(Health), typeof(EnemyContactDamage))]
[DisallowMultipleComponent]
public sealed class EnemyLife : MonoBehaviour
{
    private Health health;
    private EnemyContactDamage contact;

    private void Awake()
    {
        health = GetComponent<Health>();
        contact = GetComponent<EnemyContactDamage>();
    }

    private void OnEnable() => health.Died += Release;
    private void OnDisable() => health.Died -= Release;

    public void Initialize(Health playerHealth, EnemyDefinition definition)
    {
        health.ResetHealth(definition.MaximumHealth);
        contact.Initialize(playerHealth, definition);
    }

    private void Release()
    {
        // Deactivation stops contact and movement and returns the spawner slot immediately.
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
