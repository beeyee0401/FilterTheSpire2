using System.Reflection;
using FilterTheSpire2.Code.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2.Code.Config;

/// <summary>The settings for the first, second and third relic of each rarity, which share one row in the config.</summary>
public static class RelicSlots
{
    private static readonly Dictionary<RelicRarity, PropertyInfo[]> SlotsByRarity = new()
    {
        [RelicRarity.Common] = Properties(
            nameof(FilterTheSpire2Config.CommonRelic),
            nameof(FilterTheSpire2Config.SecondCommonRelic),
            nameof(FilterTheSpire2Config.ThirdCommonRelic)),
        [RelicRarity.Uncommon] = Properties(
            nameof(FilterTheSpire2Config.UncommonRelic),
            nameof(FilterTheSpire2Config.SecondUncommonRelic),
            nameof(FilterTheSpire2Config.ThirdUncommonRelic)),
        [RelicRarity.Rare] = Properties(
            nameof(FilterTheSpire2Config.RareRelic),
            nameof(FilterTheSpire2Config.SecondRareRelic),
            nameof(FilterTheSpire2Config.ThirdRareRelic)),
        [RelicRarity.Shop] = Properties(
            nameof(FilterTheSpire2Config.ShopRelic),
            nameof(FilterTheSpire2Config.SecondShopRelic),
            nameof(FilterTheSpire2Config.ThirdShopRelic)),
    };

    public static IReadOnlyList<PropertyInfo> GetSlots(RelicRarity rarity) => SlotsByRarity[rarity];

    /// <summary>All the settings on the same row as this one, itself first; just itself if it has a row of its own.</summary>
    public static IReadOnlyList<PropertyInfo> GetSlots(PropertyInfo setting) =>
        SlotsByRarity.Values.FirstOrDefault(slots => slots[0].Name == setting.Name) ?? [setting];

    /// <summary>Clears every pick of this rarity that <paramref name="shouldReset"/> matches.</summary>
    /// <returns>Whether anything was cleared.</returns>
    public static bool Reset(RelicRarity rarity, Func<RelicOptions, bool> shouldReset)
    {
        var changed = false;
        foreach (var slot in SlotsByRarity[rarity])
        {
            var relic = (RelicOptions)slot.GetValue(null)!;
            if (relic != RelicOptions.Any && shouldReset(relic))
            {
                slot.SetValue(null, RelicOptions.Any);
                changed = true;
            }
        }

        return changed;
    }

    private static PropertyInfo[] Properties(params string[] names) =>
        names.Select(name => typeof(FilterTheSpire2Config).GetProperty(name)!).ToArray();
}
