using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace FilterTheSpire2.Code.Cards;

public class CardRarityOdds(Rng rng, float initialOffset = -0.05f)
{
    private const float RegularUncommonOdds = 0.37f;
    private const float EliteUncommonOdds = 0.4f;
    private const float BossCommonOdds = 0.0f;
    private const float BossUncommonOdds = 0.0f;
    private const float BossRareOdds = 1f;
    private const float ShopUncommonOdds = 0.37f;
    private const float _baseRarityOffset = -0.05f;
    private const float _maxRarityOffset = 0.4f;

    private float CurrentValue { get; set; } = initialOffset;

    private static float GetValueForAscension(
        AscensionLevel level,
        float ascensionValue,
        float fallbackValue)
    {
        return (int)level > (int)AscensionLevel.Scarcity ? ascensionValue : fallbackValue;
    }

    private static float GetRegularCommonOdds(AscensionLevel level) => GetValueForAscension(level, 0.615f, 0.6f);
    private static float GetRarityGrowth(AscensionLevel level) => GetValueForAscension(level, 0.005f, 0.01f);
    private static float GetRegularRareOdds(AscensionLevel level) => GetValueForAscension(level, 0.0149f, 0.03f);
    private static float GetEliteCommonOdds(AscensionLevel level) => GetValueForAscension(level, 0.549f, 0.5f);
    private static float GetEliteRareOdds(AscensionLevel level) => GetValueForAscension(level, 0.05f, 0.1f);
    private static float GetShopCommonOdds(AscensionLevel level) => GetValueForAscension(level, 0.585f, 0.54f);
    private static float GetShopRareOdds(AscensionLevel level) => GetValueForAscension(level, 0.045f, 0.09f);

    // public CardRarity Roll(CardRarityOddsType type)
    // {
    //   CardRarity cardRarity = RollWithoutChangingFutureOdds(type, type == CardRarityOddsType.BossEncounter ? 0.0f : CurrentValue);
    //   if (cardRarity == CardRarity.Rare)
    //     CurrentValue = _baseRarityOffset;
    //   else
    //     CurrentValue = Math.Min(CurrentValue + GetRarityGrowth, _maxRarityOffset);
    //   return cardRarity;
    // }

    // public CardRarity RollWithoutChangingFutureOdds(CardRarityOddsType oddsType)
    // {
    //   return RollWithoutChangingFutureOdds(oddsType, CurrentValue);
    // }
    //
    // public CardRarity RollWithoutChangingFutureOdds(CardRarityOddsType type, float offset)
    // {
    //   float num1 = rng.NextFloat();
    //   float num2 = GetBaseOdds(type, CardRarity.Rare) + offset;
    //   Log.Info($"Card rarity: Rolled {num1}, need < {num2} for rare (offset = {offset})");
    //   if ((double)num1 < (double)num2)
    //     return CardRarity.Rare;
    //   return (double)num1 < (double)GetBaseOdds(type, CardRarity.Uncommon) + (double)num2
    //     ? CardRarity.Uncommon
    //     : CardRarity.Common;
    // }

    public CardRarity RollWithBaseOdds(
        AscensionLevel ascensionLevel,
        CardRarityOddsType type)
    {
        var (rareBelow, uncommonBelow) = BaseThresholds(ascensionLevel, type);
        var roll = rng.NextFloat();

        if (roll < rareBelow)
        {
            return CardRarity.Rare;
        }

        return roll < uncommonBelow
            ? CardRarity.Uncommon
            : CardRarity.Common;
    }

    /// <summary>
    /// <see cref="RollWithBaseOdds"/>'s cut-offs: a roll below the first is rare, below the second
    /// uncommon. The second is summed in float, as the roll compares against it.
    /// </summary>
    public static (float RareBelow, float UncommonBelow) BaseThresholds(
        AscensionLevel ascensionLevel,
        CardRarityOddsType type)
    {
        var rareOdds = GetBaseOdds(ascensionLevel, type, CardRarity.Rare);
        var uncommonOdds = GetBaseOdds(ascensionLevel, type, CardRarity.Uncommon);
        float uncommonBelow = rareOdds + uncommonOdds;
        return (rareOdds, uncommonBelow);
    }

    private static float GetBaseOdds(AscensionLevel ascensionLevel, CardRarityOddsType type, CardRarity rarity)
    {
        return type switch
        {
            CardRarityOddsType.RegularEncounter => rarity switch
            {
                CardRarity.Common => GetRegularCommonOdds(ascensionLevel),
                CardRarity.Uncommon => RegularUncommonOdds,
                CardRarity.Rare => GetRegularRareOdds(ascensionLevel),
                _ => throw new ArgumentOutOfRangeException(nameof(rarity))
            },
            CardRarityOddsType.EliteEncounter => rarity switch
            {
                CardRarity.Common => GetEliteCommonOdds(ascensionLevel),
                CardRarity.Uncommon => EliteUncommonOdds,
                CardRarity.Rare => GetEliteRareOdds(ascensionLevel),
                _ => throw new ArgumentOutOfRangeException(nameof(rarity))
            },
            CardRarityOddsType.BossEncounter => rarity switch
            {
                CardRarity.Common => BossCommonOdds,
                CardRarity.Uncommon => BossUncommonOdds,
                CardRarity.Rare => BossRareOdds,
                _ => throw new ArgumentOutOfRangeException(nameof(rarity))
            },
            CardRarityOddsType.Shop => rarity switch
            {
                CardRarity.Common => GetShopCommonOdds(ascensionLevel),
                CardRarity.Uncommon => ShopUncommonOdds,
                CardRarity.Rare => GetShopRareOdds(ascensionLevel),
                _ => throw new ArgumentOutOfRangeException(nameof(rarity))
            },
            CardRarityOddsType.Uniform => rarity switch
            {
                CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare => 0.33f,
                _ => throw new ArgumentOutOfRangeException(nameof(rarity))
            },
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }
}