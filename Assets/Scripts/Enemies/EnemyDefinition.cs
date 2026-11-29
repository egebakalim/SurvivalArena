using UnityEngine;

[CreateAssetMenu(menuName = "Survival Arena/Enemy Definition")]
public sealed class EnemyDefinition : ScriptableObject
{
    [SerializeField] private string displayName = "Grunt";
    [SerializeField, Min(0f)] private float movementSpeed = 2.2f;

    [SerializeField, Min(1)] private int maximumHealth = 20;
    [SerializeField, Min(0)] private int contactDamage = 10;
    [SerializeField, Min(0f)] private float contactCooldown = 1f;

    [SerializeField, Min(1)] private int experienceReward = 5;

    public int ExperienceReward => experienceReward;
    public int MaximumHealth => maximumHealth;
    public int ContactDamage => contactDamage;
    public float ContactCooldown => contactCooldown;
    public string DisplayName => displayName;
    public float MovementSpeed => movementSpeed;
}
