using FilterTheSpire2.Code.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>What the player can choose in an event, in the game's own words where it has them.</summary>
public static class EventChoices
{
    private const string FirstPage = "INITIAL";

    /// <summary>Events whose first page only has a button to go on, with the page the choices are on.</summary>
    private static readonly Dictionary<EventOptions, string> ChoicePages = new()
    {
        [EventOptions.MuseumOfTorture] = "DISPLAY",
        [EventOptions.WaterfallOfObviousSecrets] = "ENTER",
    };

    /// <summary>
    /// The choices to show, from top to bottom like in the event. The order is only in the game's code, and its texts
    /// also have choices that aren't used, or that replace one the player can't take. Events that aren't here only
    /// have the mod's own text: The Merchant??? has no choices, Relic Trader has the same trade up to three times, and
    /// Colorful Philosophers has every character but offers up to three.
    /// </summary>
    public static readonly IReadOnlyDictionary<EventOptions, string[]> GameChoices = new Dictionary<EventOptions, string[]>
    {
        [EventOptions.BrainLeech] = ["SHARE_KNOWLEDGE", "RIP"],
        [EventOptions.CrystalSphere] = ["UNCOVER_FUTURE", "PAYMENT_PLAN"],
        [EventOptions.DollRoom] = ["RANDOM", "TAKE_SOME_TIME", "EXAMINE"],
        [EventOptions.MuseumOfTorture] = ["TAKE", "BREAK_OUT"],
        [EventOptions.PotionCourier] = ["GRAB_POTIONS", "RANSACK"],
        [EventOptions.RanwidTheElder] = ["POTION", "GOLD", "RELIC"],
        [EventOptions.RoomFullOfCheese] = ["GORGE", "SEARCH"],
        [EventOptions.SelfHelpBook] = ["READ_THE_BACK", "READ_PASSAGE", "READ_ENTIRE_BOOK"],
        [EventOptions.SlipperyBridge] = ["OVERCOME", "HOLD_ON_0"],
        [EventOptions.StoneOfAllTime] = ["LIFT", "PUSH"],
        [EventOptions.Symbiote] = ["APPROACH", "KILL_WITH_FIRE"],
        [EventOptions.TeaMaster] = ["BONE_TEA", "EMBER_TEA", "TEA_OF_DISCOURTESY"],
        [EventOptions.TheFutureOfPotions] = ["POTION"],
        [EventOptions.TheLegendsWereTrue] = ["NAB_THE_MAP", "SLOWLY_FIND_AN_EXIT"],
        [EventOptions.ThisOrThat] = ["PLAIN", "ORNATE"],
        [EventOptions.WarHistorianRepy] = ["UNLOCK_CAGE", "UNLOCK_CHEST"],
        [EventOptions.WelcomeToWongos] = ["BARGAIN_BIN", "FEATURED_ITEM", "MYSTERY_BOX", "LEAVE"],

        [EventOptions.AromaOfChaos] = ["LET_GO", "MAINTAIN_CONTROL"],
        [EventOptions.ByrdonisNest] = ["EAT", "TAKE"],
        [EventOptions.DenseVegetation] = ["TRUDGE_ON", "REST"],
        [EventOptions.JungleMazeAdventure] = ["SOLO_QUEST", "JOIN_FORCES"],
        [EventOptions.LuminousChoir] = ["REACH_INTO_THE_FLESH", "OFFER_TRIBUTE"],
        [EventOptions.MorphicGrove] = ["GROUP", "LONER"],
        [EventOptions.SapphireSeed] = ["EAT", "PLANT"],
        [EventOptions.SunkenStatue] = ["GRAB_SWORD", "DIVE_INTO_WATER"],
        [EventOptions.TabletOfTruth] = ["DECIPHER_1", "SMASH"],
        [EventOptions.UnrestSite] = ["REST", "KILL"],
        [EventOptions.Wellspring] = ["BOTTLE", "BATHE"],
        [EventOptions.WhisperingHollow] = ["GOLD", "HUG"],
        [EventOptions.WoodCarvings] = ["BIRD", "SNAKE", "TORUS"],

        [EventOptions.AbyssalBaths] = ["IMMERSE", "ABSTAIN"],
        [EventOptions.DrowningBeacon] = ["BOTTLE", "CLIMB"],
        [EventOptions.EndlessConveyor] = ["OBSERVE_CHEF"],
        [EventOptions.PunchOff] = ["NAB", "I_CAN_TAKE_THEM"],
        [EventOptions.SpiralingWhirlpool] = ["OBSERVE", "DRINK"],
        [EventOptions.SunkenTreasury] = ["FIRST_CHEST", "SECOND_CHEST"],
        [EventOptions.DoorsOfLightAndDark] = ["LIGHT", "DARK"],
        [EventOptions.TrashHeap] = ["DIVE_IN", "GRAB"],
        [EventOptions.WaterfallOfObviousSecrets] = ["BE_NICE", "BEAT_UP", "NEGOTIATE"],
        [EventOptions.WaterloggedScriptorium] = ["BLOODY_INK", "TENTACLE_QUILL", "PRICKLY_SPONGE"],
        [EventOptions.WuppyInTrouble] = ["HELP_IMMEDIATELY", "BE_CAUTIOUS", "IGNORE"],

        [EventOptions.Amalgamator] = ["COMBINE_STRIKES", "COMBINE_DEFENDS"],
        [EventOptions.Bugslayer] = ["EXTERMINATION", "SQUASH"],
        [EventOptions.ColossalFlower] = ["EXTRACT_CURRENT_PRIZE_1", "REACH_DEEPER_1"],
        [EventOptions.FieldOfManSizedHoles] = ["RESIST", "ENTER_YOUR_HOLE"],
        [EventOptions.InfestedAutomaton] = ["STUDY", "TOUCH_CORE"],
        [EventOptions.LostWisp] = ["CLAIM", "SEARCH"],
        [EventOptions.SpiritGrafter] = ["LET_IT_IN", "REJECTION"],
        [EventOptions.TheLanternKey] = ["RETURN_THE_KEY", "KEEP_THE_KEY"],
        [EventOptions.ZenWeaver] = ["BREATHING_TECHNIQUES", "EMOTIONAL_AWARENESS", "ARACHNID_ACUPUNCTURE"],

        [EventOptions.BattlewornDummy] = ["SETTING_1", "SETTING_2", "SETTING_3"],
        [EventOptions.GraveOfTheForgotten] = ["CONFRONT", "ACCEPT"],
        [EventOptions.HungryForMushrooms] = ["BIG_MUSHROOM", "FRAGRANT_MUSHROOM"],
        [EventOptions.Reflections] = ["TOUCH_A_MIRROR", "SHATTER"],
        [EventOptions.RoundTeaParty] = ["ENJOY_TEA", "PICK_FIGHT"],
        [EventOptions.ShrineOfTheWarlord] = ["TAKE_WEAPON", "TAKE_SHIELD", "TAKE_WINGS"],
        [EventOptions.ThermaeNonupeipe] = ["THERMAL_BATHS", "PRIVATE_OASIS", "DRINK_WATERS"],
        [EventOptions.TinkerTime] = ["CHOOSE_CARD_TYPE"],
        [EventOptions.Trial] = ["ACCEPT", "REJECT"],
    };

    /// <summary>
    /// Stand-ins for what the game only works out when the player enters the event, from its CalculateVars and
    /// GenerateInitialOptions. Without them the texts would show the starting value, such as 0 gold.
    /// </summary>
    private static readonly Dictionary<EventOptions, (string Variable, string Text)[]> Unknowns = new()
    {
        [EventOptions.CrystalSphere] = [("UncoverFutureCost", "51-99")],
        [EventOptions.DenseVegetation] = [("Gold", "61-99"), ("Heal", "30% of your Max")],
        [EventOptions.JungleMazeAdventure] = [("SoloGold", "135-164"), ("JoinForcesGold", "35-64")],
        [EventOptions.LostWisp] = [("Gold", "45-75")],
        [EventOptions.LuminousChoir] = [("Gold", "100-149")],
        [EventOptions.RanwidTheElder] = [("Potion", "a random Potion"), ("Relic", "a random Relic")],
        [EventOptions.SlipperyBridge] = [("RandomCard", "A random card")],
        [EventOptions.SpiralingWhirlpool] = [("Heal", "33% of your Max")],
        [EventOptions.StoneOfAllTime] = [("DrinkRandomPotion", "a random Potion")],
        [EventOptions.SunkenStatue] = [("Gold", "101-121")],
        [EventOptions.SunkenTreasury] = [("SmallChestGold", "52-67"), ("LargeChestGold", "303-363")],
        [EventOptions.TheFutureOfPotions] = [("Potion", "the Potion"), ("Rarity", "same-rarity"), ("Type", "card")],
        [EventOptions.ThermaeNonupeipe] = [("DrinkRelicName", "a random Nonupeipe Relic")],
        [EventOptions.ThisOrThat] = [("Gold", "41-68")],
        [EventOptions.WelcomeToWongos] = [("RandomRelic", "a random Rare Relic")],
        [EventOptions.WhisperingHollow] = [("Gold", "26-44")],
        [EventOptions.WuppyInTrouble] = [("HpLoss", "5% of your current")],
    };

    /// <summary>One paragraph per choice, its name above what it does, as BBCode that a plain RichTextLabel can show. Empty for "Any".</summary>
    public static string GetText(object? option)
    {
        if (option is not EventOptions choice || EventDetails.FindEvent(option) is not { } model)
        {
            return "";
        }

        var lines = new List<string>();
        if (LocString.GetIfExists("settings_ui", $"FILTERTHESPIRE2-EVENT_CHOICES.{choice}") is { } ownText)
        {
            lines.Add(ownText.GetRawText());
        }

        if (GameChoices.TryGetValue(choice, out var ids))
        {
            try
            {
                lines.AddRange(GetGameLines(choice, model, ids));
            }
            catch (Exception e)
            {
                // A game update can change an event's texts or variables. The event can still be picked without them.
                MainFile.Logger.Error($"Could not read the choices of {choice}: {e}");
            }
        }

        return RelicImages.ToPlainBbCode(string.Join("\n", lines));
    }

    private static IEnumerable<string> GetGameLines(EventOptions choice, EventModel model, string[] ids)
    {
        var prefix = $"{model.Id.Entry}.pages.{ChoicePages.GetValueOrDefault(choice, FirstPage)}.options.";

        return ids
            .Select(id =>
            {
                var title = Format(choice, model, $"{prefix}{id}.title");
                var description = Format(choice, model, $"{prefix}{id}.description");
                if (description.Length == 0)
                {
                    // Choices that are just a relic use the relic's own text.
                    description = ModelDb.AllRelics.FirstOrDefault(relic => relic.Id.Entry == id)
                        ?.DynamicEventDescription.GetFormattedText() ?? "";
                }

                return description.Length == 0 ? $"[gold]{title}[/gold]" : $"[gold]{title}[/gold][br]{description}";
            })
            .ToList();
    }

    private static string Format(EventOptions choice, EventModel model, string key)
    {
        if (LocString.GetIfExists(model.LocTable, key) is not { } text)
        {
            return "";
        }

        model.DynamicVars.AddTo(text);
        text.Add("IsMultiplayer", false);

        foreach (var (variable, standIn) in Unknowns.GetValueOrDefault(choice, []))
        {
            text.Add(variable, standIn);
        }

        switch (choice)
        {
            case EventOptions.MuseumOfTorture:
                text.Add("Relic", string.Join(" / ", new RelicModel[]
                {
                    ModelDb.Relic<ObsidianVice>(), ModelDb.Relic<Thumbscrew>(), ModelDb.Relic<TormentousCollar>()
                }.Select(relic => relic.Title.GetFormattedText())));
                break;
            case EventOptions.TheFutureOfPotions when key.EndsWith(".title"):
                text.Add("Rarity", "any"); // "Insert {Rarity} Potion"
                break;
            case EventOptions.ThermaeNonupeipe:
                text.Add("BathTowelDescription", ModelDb.Relic<BathTowel>().DynamicEventDescription);
                text.Add("BathRobesDescription", ModelDb.Relic<BathRobes>().DynamicEventDescription);
                break;
        }

        return text.GetFormattedText();
    }
}
