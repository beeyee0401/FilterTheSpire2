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

    public static readonly ImmutableArray<OrobasOptions> List3 =
    [
        OrobasOptions.TouchOfOrobas,
        OrobasOptions.ArchaicTooth,
    ];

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
            List3.ToList()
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
