using UnityEngine;

[CreateAssetMenu(menuName = "Survival Arena/Enemy Definition")]
public sealed class EnemyDefinition : ScriptableObject
{
    [SerializeField] private string displayName = "Grunt";
    [SerializeField, Min(0f)] private float movementSpeed = 2.2f;

    public string DisplayName => displayName;
    public float MovementSpeed => movementSpeed;
}
