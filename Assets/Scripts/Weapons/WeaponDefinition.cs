using UnityEngine;

[CreateAssetMenu(menuName = "Survival Arena/Weapon Definition")]
public sealed class WeaponDefinition : ScriptableObject
{
    [SerializeField] private string displayName = "Magic Bolt";
    [SerializeField, Min(1)] private int damage = 10;
    [SerializeField, Min(0.01f)] private float attackInterval = 0.6f;
    [SerializeField, Min(0.01f)] private float targetingRange = 6f;
    [SerializeField, Min(0.01f)] private float projectileSpeed = 12f;
    [SerializeField, Min(0.01f)] private float projectileLifetime = 1.5f;
    [SerializeField] private Projectile projectilePrefab;

    public string DisplayName => displayName;
    public int Damage => damage;
    public float AttackInterval => attackInterval;
    public float TargetingRange => targetingRange;
    public float ProjectileSpeed => projectileSpeed;
    public float ProjectileLifetime => projectileLifetime;
    public Projectile ProjectilePrefab => projectilePrefab;

    private void OnValidate()
    {
        damage = Mathf.Max(1, damage);
        attackInterval = Mathf.Max(0.01f, attackInterval);
        targetingRange = Mathf.Max(0.01f, targetingRange);
        projectileSpeed = Mathf.Max(0.01f, projectileSpeed);
        projectileLifetime = Mathf.Max(0.01f, projectileLifetime);
    }
}
