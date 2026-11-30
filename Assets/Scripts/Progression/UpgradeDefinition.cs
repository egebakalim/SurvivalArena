using UnityEngine;

public enum UpgradeType { WeaponDamage, AttackInterval, MovementSpeed, AttractionRadius, MaximumHealth, TargetingRange, UnlockWeapon, ImproveWeapon }

[CreateAssetMenu(menuName = "Survival Arena/Upgrade Definition")]
public sealed class UpgradeDefinition : ScriptableObject
{
    [SerializeField] private string identifier;
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private UpgradeType type;
    [SerializeField, Min(0.001f)] private float magnitude;
    [SerializeField, Min(1)] private int maximumRank = 5;
    [SerializeField] private Sprite icon;

    [SerializeField] private WeaponKind weapon;
    public WeaponKind Weapon => weapon;

    public string Identifier => identifier;
    public string DisplayName => displayName;
    public string Description => description;
    public UpgradeType Type => type;
    public float Magnitude => magnitude;
    public int MaximumRank => maximumRank;
    public Sprite Icon => icon;
}
