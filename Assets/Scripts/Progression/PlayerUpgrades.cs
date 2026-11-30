using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerUpgrades : MonoBehaviour
{
    [SerializeField] private PlayerExperience experience;
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private Health health;
    [SerializeField] private WeaponInventory inventory;
    [SerializeField] private UpgradeDefinition[] catalog;

    private readonly Dictionary<string, int> ranks = new();
    private readonly List<UpgradeDefinition> choices = new();
    public IReadOnlyList<UpgradeDefinition> Choices => choices;
    public PlayerExperience Experience => experience;
    public int OfferVersion { get; private set; }

    public int Rank(UpgradeDefinition upgrade) => ranks.TryGetValue(upgrade.Identifier, out int rank) ? rank : 0;

    public bool IsEligible(UpgradeDefinition upgrade)
    {
        if (!upgrade || Rank(upgrade) >= upgrade.MaximumRank) return false;
        int level = inventory.Level(upgrade.Weapon);
        if (upgrade.Type == UpgradeType.UnlockWeapon) return level == 0;
        if (upgrade.Type == UpgradeType.ImproveWeapon) return level > 0 && level < WeaponInventory.MaximumLevel;
        return true;
    }

    public int WeaponLevel(WeaponKind weapon) => inventory.Level(weapon);

    internal bool PrepareOffer()
    {
        choices.Clear();
        if (experience.PendingSelections == 0) return false;
        foreach (var upgrade in catalog)
            if (IsEligible(upgrade)) choices.Add(upgrade);

        if (choices.Count == 0)
        {
            experience.ClearExhaustedSelections();
            return false;
        }

        // Partial Fisher-Yates shuffle samples up to three choices without replacement.
        int count = Mathf.Min(3, choices.Count);
        for (int i = 0; i < count; i++)
        {
            int j = Random.Range(i, choices.Count);
            (choices[i], choices[j]) = (choices[j], choices[i]);
        }
        choices.RemoveRange(count, choices.Count - count);
        OfferVersion++;
        return true;
    }

    internal bool TryApply(UpgradeDefinition upgrade, int version)
    {
        if (version != OfferVersion || !upgrade || !choices.Contains(upgrade)) return false;
        int rank = Rank(upgrade);
        if (!IsEligible(upgrade)) return false;
        choices.Clear();
        ranks[upgrade.Identifier] = rank + 1;
        experience.ResolveSelection();
        float amount = upgrade.Magnitude;
        switch (upgrade.Type)
        {
            case UpgradeType.UnlockWeapon:
            case UpgradeType.ImproveWeapon: inventory.Advance(upgrade.Weapon); break;
            case UpgradeType.WeaponDamage: inventory.DamageBonus += amount; break;
            case UpgradeType.AttackInterval: inventory.IntervalReduction += amount; break;
            case UpgradeType.TargetingRange: inventory.RangeBonus += amount; break;
            case UpgradeType.MovementSpeed: movement.SpeedBonus += amount; break;
            case UpgradeType.AttractionRadius: experience.AttractionMultiplier += amount; break;
            case UpgradeType.MaximumHealth: health.IncreaseCapacityAndHeal(Mathf.RoundToInt(amount)); break;
        }
        return true;
    }
}
