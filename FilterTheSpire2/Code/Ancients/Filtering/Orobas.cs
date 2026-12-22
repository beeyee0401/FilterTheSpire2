using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Helpers;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Orobas : AbstractAncient
{
    public const string AncientId = "OROBAS";

    // Shared with the GPU search. One relic is picked from each list, in order; list 1's third
    // entry is decided by a float roll first.

    /// <summary>List 1 without its third entry.</summary>
    public static readonly ImmutableArray<OrobasOptions> List1Fixed =
    [
        OrobasOptions.ElectricShrymp,
        OrobasOptions.GlassEye,
    ];

    /// <summary><c>NextFloat()</c> below this makes list 1's third entry Prismatic Gem, otherwise Sea Glass.</summary>
    public const double PrismaticGemChance = 0.3333333134651184;

    public const OrobasOptions List1ThirdIfBelow = OrobasOptions.PrismaticGem;
    public const OrobasOptions List1ThirdOtherwise = OrobasOptions.SeaGlass;

    public static readonly ImmutableArray<OrobasOptions> List2 =
    [
        OrobasOptions.AlchemicalCoffer,
        OrobasOptions.Driftwood,
        OrobasOptions.RadiantPearl,
        OrobasOptions.SandCastle
    ];

    /// <summary>List 3 with both of its conditions met.</summary>
    public static readonly ImmutableArray<OrobasOptions> List3 =
    [
        OrobasOptions.TouchOfOrobas,
        OrobasOptions.ArchaicTooth,
    ];

    /// <summary>
    /// Stands in for the game's "locked" option, offered in list 3's place when neither of its
    /// relics is available. It is no relic, so it never matches a wanted one.
    /// </summary>
    public const OrobasOptions LockedList3Option = OrobasOptions.Any;

    /// <summary>
    /// List 3 as the game builds it: Touch of Orobas while the player has their starter relic,
    /// Archaic Tooth while their transcendence starter card is in the deck, else the locked option.
    /// </summary>
    public static ImmutableArray<OrobasOptions> BuildList3(ConditionScenario scenario)
    {
        var list = ImmutableArray.CreateBuilder<OrobasOptions>();
        if (scenario.IsMet(AncientCondition.TouchOfOrobas)) list.Add(OrobasOptions.TouchOfOrobas);
        if (scenario.IsMet(AncientCondition.ArchaicTooth)) list.Add(OrobasOptions.ArchaicTooth);
        if (list.Count == 0) list.Add(LockedList3Option);
        return list.ToImmutable();
    }

    /// <summary>
    /// The versions of list 3 to check for <paramref name="wanted"/>; it must be offered with every
    /// one. Only list 3 has conditions, and it is picked from last, so for a relic in lists 1 or 2
    /// one version is enough. Shared with the GPU search.
    /// </summary>
    public static IReadOnlyList<ImmutableArray<OrobasOptions>> GetList3Variants(
        AncientConditionSettings conditions, OrobasOptions wanted)
    {
        if (!List3.Contains(wanted))
        {
            return [List3];
        }

        AncientCondition own = wanted == OrobasOptions.TouchOfOrobas
            ? AncientCondition.TouchOfOrobas
            : AncientCondition.ArchaicTooth;

        return conditions.Scenarios([AncientCondition.TouchOfOrobas, AncientCondition.ArchaicTooth], own)
            .Select(BuildList3)
            .ToList();
    }

    public Orobas()
    {
        Id = AncientId;
    }

    /// <summary>
    /// Whether the search wants Sea Glass for a specific other character. Only then does the first
    /// draw (which character Sea Glass is for) matter; otherwise it is a throwaway draw.
    /// </summary>
    public static bool ChecksSeaGlassCharacter =>
        FilterTheSpire2Config.Character != CharacterOptions.Any &&
        FilterTheSpire2Config.SeaGlassCharacter != CharacterOptions.Any &&
        FilterTheSpire2Config.Character != FilterTheSpire2Config.SeaGlassCharacter &&
        FilterTheSpire2Config.OrobasOptions == OrobasOptions.SeaGlass;

    /// <summary>The characters Sea Glass can be for: everyone but the player's character.</summary>
    public static List<CharacterOptions> SeaGlassCharacters() =>
        CharacterMapping.AllCharacters
            .Where(c => c != FilterTheSpire2Config.Character)
            .ToList();

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not OrobasOptions relic)
        {
            return true;
        }

        foreach (var list3 in GetList3Variants(Conditions, relic))
        {
            if (!Offers(seed, relic, list3))
            {
                return false;
            }
        }

        return true;
    }

    private bool Offers(ulong seed, OrobasOptions relic, ImmutableArray<OrobasOptions> list3)
    {
        var rng = RngHelper.GetEventRng(seed, Id!);
        CharacterOptions? seaGlassChar = null;
        if (ChecksSeaGlassCharacter)
        {
            seaGlassChar = rng.NextItem(CharacterMapping.AllCharacters
                .Where(c => c != FilterTheSpire2Config.Character));
        }
        else
        {
            rng.NextItem([0]);
        }

        var list1 = new List<OrobasOptions>(List1Fixed)
        {
            rng.NextFloat() < PrismaticGemChance ? List1ThirdIfBelow : List1ThirdOtherwise
        };

        var optionLists = new List<List<OrobasOptions>>()
        {
            list1,
            List2.ToList(),
            list3.ToList()
        };

        foreach (var optionList in optionLists)
        {
            var option =  rng.NextItem(optionList);
            if (option == relic && (seaGlassChar == null || seaGlassChar == FilterTheSpire2Config.SeaGlassCharacter))
            {
                return true;
            }
        }

        return false;
    }
}
