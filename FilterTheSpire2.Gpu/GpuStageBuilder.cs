namespace FilterTheSpire2.Gpu;

/// <summary>
/// Host-side helpers that turn an ancient's option lists (as plain ints, e.g. enum values) into
/// stage parameters. Keeping the position arithmetic here, rather than in the mod, means it is
/// covered by this library's tests, which compare every stage against really shuffling the lists.
///
/// Each method mirrors the shape of one ancient's <c>CheckOptions</c> in the mod. A wanted value
/// that can never be offered yields <see cref="GpuAncientKind.Never"/>.
/// </summary>
public static class GpuStageBuilder
{
    /// <summary>
    /// Neow. Draws: one pick from <paramref name="cursed"/>; then, for each of the three coin flips
    /// in order, one <c>NextBool</c> appending <c>WhenTrue</c> or <c>WhenFalse</c> to the positive
    /// list (the first flip is skipped entirely when the cursed pick is
    /// <paramref name="skipsFirstFlip"/>); then a shuffle; <paramref name="take"/> positives are offered.
    /// </summary>
    /// <param name="removedBy">Positive options removed when a given cursed option is picked.</param>
    /// <param name="table">The table to append this stage's data to.</param>
    public static GpuNeowStage Neow(
        ulong nameHash,
        IReadOnlyList<int> cursed,
        IReadOnlyList<int> positive,
        IReadOnlyDictionary<int, int[]> removedBy,
        int skipsFirstFlip,
        IReadOnlyList<(int WhenTrue, int WhenFalse)> flips,
        int take,
        int target,
        List<int> table)
    {
        if (flips.Count != 3) throw new ArgumentException("Neow has three coin flips", nameof(flips));

        var stage = new GpuNeowStage
        {
            Active = 1,
            NameHash = nameHash,
            CursedCount = cursed.Count,
            TargetCursed = IndexOf(cursed, target),
            TableOffset = table.Count,
            SkipsFirstFlipCursed = IndexOf(cursed, skipsFirstFlip),
            TargetFlip = -1,
            Take = take,
        };

        for (var f = 0; f < flips.Count; f++)
        {
            if (flips[f].WhenTrue == target) { stage.TargetFlip = f; stage.TargetFlipSide = 1; }
            else if (flips[f].WhenFalse == target) { stage.TargetFlip = f; stage.TargetFlipSide = 0; }
        }

        foreach (var c in cursed)
        {
            var removed = removedBy.TryGetValue(c, out var r) ? r : [];
            var remaining = positive.Where(o => !removed.Contains(o)).ToList();
            table.Add(IndexOf(remaining, target));
            table.Add(remaining.Count);
        }

        return stage;
    }

    /// <summary>
    /// Pael, Tezcatara with conditional relics: the target must be offered by every version of the
    /// lists. The first version sets the stage; the others may differ only in the target's list
    /// (one pick per list whatever its size, so no other list matters).
    /// </summary>
    public static GpuAncientStage PickListsVariants(
        ulong nameHash, IReadOnlyList<IReadOnlyList<IReadOnlyList<int>>> variants, int target)
    {
        if (variants.Count == 0) throw new ArgumentException("at least one version", nameof(variants));

        var stage = PickLists(nameHash, variants[0], target);
        if (stage.Kind != (int)GpuAncientKind.PickLists) return stage;

        for (var v = 1; v < variants.Count; v++)
        {
            var lists = variants[v];
            if (lists.Count != variants[0].Count) throw new ArgumentException("versions must have the same lists", nameof(variants));
            for (var l = 0; l < lists.Count; l++)
                if (l != stage.P3 && SlotMask(lists[l], target) != 0)
                    throw new ArgumentException("the target must stay in the same list", nameof(variants));

            var wanted = lists[stage.P3];
            var mask = SlotMask(wanted, target);
            if (mask == 0) return Never(nameHash);
            AddAlt(ref stage, wanted.Count, mask, PrimarySize(stage), stage.P4);
        }

        return stage;
    }

    /// <summary>Pael, Tezcatara: one pick per list, in order.</summary>
    public static GpuAncientStage PickLists(ulong nameHash, IReadOnlyList<IReadOnlyList<int>> lists, int target)
    {
        if (lists.Count is < 1 or > 3) throw new ArgumentException("one to three lists", nameof(lists));

        for (var l = 0; l < lists.Count; l++)
        {
            var mask = SlotMask(lists[l], target);
            if (mask == 0) continue;

            return new GpuAncientStage
            {
                Kind = (int)GpuAncientKind.PickLists,
                NameHash = nameHash,
                P0 = lists[0].Count,
                P1 = lists.Count > 1 ? lists[1].Count : 1,
                P2 = lists.Count > 2 ? lists[2].Count : 1,
                P3 = l,
                P4 = mask,
            };
        }

        return Never(nameHash);
    }

    /// <summary>
    /// Orobas: a character draw of <paramref name="characterDrawSize"/> (only checked when
    /// <paramref name="wantedCharacter"/> is not -1, i.e. a specific Sea Glass character is wanted),
    /// a float choosing list 1's third entry, then one pick from each of the three lists.
    /// </summary>
    /// <param name="list1">List 1 with its third entry left out.</param>
    public static GpuAncientStage Orobas(
        ulong nameHash,
        int characterDrawSize,
        int wantedCharacter,
        IReadOnlyList<int> list1,
        int list1ThirdIfBelow,
        int list1ThirdOtherwise,
        IReadOnlyList<int> list2,
        IReadOnlyList<int> list3,
        int target) =>
        Orobas(nameHash, characterDrawSize, wantedCharacter, list1, list1ThirdIfBelow, list1ThirdOtherwise,
            list2, [list3], target);

    /// <summary>
    /// <see cref="Orobas(ulong,int,int,IReadOnlyList{int},int,int,IReadOnlyList{int},IReadOnlyList{int},int)"/>
    /// with every version of list 3 (one or two relics, depending on the player); a target in list 3
    /// must be offered by each.
    /// </summary>
    public static GpuAncientStage Orobas(
        ulong nameHash,
        int characterDrawSize,
        int wantedCharacter,
        IReadOnlyList<int> list1,
        int list1ThirdIfBelow,
        int list1ThirdOtherwise,
        IReadOnlyList<int> list2,
        IReadOnlyList<IReadOnlyList<int>> list3Variants,
        int target)
    {
        if (list3Variants.Count == 0) throw new ArgumentException("at least one version of list 3", nameof(list3Variants));
        var list3 = list3Variants[0];
        if (list1.Count != 2 || list2.Count != 4 || list3Variants.Any(l => l.Count is < 1 or > 2))
            throw new ArgumentException("Orobas's lists are 3, 4 and 1-2 long");

        var stage = new GpuAncientStage
        {
            Kind = (int)GpuAncientKind.Orobas,
            NameHash = nameHash,
            P0 = characterDrawSize,
            P1 = wantedCharacter,
            P5 = list3.Count,
        };

        if (target == list1ThirdIfBelow || target == list1ThirdOtherwise)
        {
            stage.P2 = 0;
            stage.P3 = 1 << 2;
            stage.P4 = target == list1ThirdIfBelow ? 1 : 2;
            return stage;
        }

        IReadOnlyList<int>[] lists = [list1, list2, list3];
        for (var l = 0; l < lists.Length; l++)
        {
            var mask = SlotMask(lists[l], target);
            if (mask == 0) continue;
            stage.P2 = l;
            stage.P3 = mask;
            if (l != 2) return stage; // list 3 is picked after, so its versions don't matter

            for (var v = 1; v < list3Variants.Count; v++)
            {
                var altMask = SlotMask(list3Variants[v], target);
                if (altMask == 0) return Never(nameHash);
                AddAlt(ref stage, list3Variants[v].Count, altMask, list3.Count, mask);
            }

            return stage;
        }

        return Never(nameHash);
    }

    /// <summary>
    /// Nonupeipe, Tanx with a conditional relic: the target must be among the first
    /// <paramref name="take"/> after shuffling every version of the list (the same stream seeds
    /// each shuffle, so only the length and the target's position differ).
    /// </summary>
    public static GpuAncientStage ShuffleTakeVariants(
        ulong nameHash, int burn, IReadOnlyList<IReadOnlyList<int>> variants, int take, int target)
    {
        if (variants.Count == 0) throw new ArgumentException("at least one version", nameof(variants));

        var stage = ShuffleTake(nameHash, burn, variants[0], take, target);
        if (stage.Kind != (int)GpuAncientKind.ShuffleTake) return stage;

        for (var v = 1; v < variants.Count; v++)
        {
            var pos = IndexOf(variants[v], target);
            if (pos < 0) return Never(nameHash);
            AddAlt(ref stage, variants[v].Count, pos, stage.P1, stage.P2);
        }

        return stage;
    }

    /// <summary>Nonupeipe, Tanx: burn draws, shuffle the list, offer the first <paramref name="take"/>.</summary>
    public static GpuAncientStage ShuffleTake(ulong nameHash, int burn, IReadOnlyList<int> list, int take, int target)
    {
        var pos = IndexOf(list, target);
        if (pos < 0) return Never(nameHash);

        return new GpuAncientStage
        {
            Kind = (int)GpuAncientKind.ShuffleTake,
            NameHash = nameHash,
            P0 = burn,
            P1 = list.Count,
            P2 = pos,
            P3 = take,
        };
    }

    /// <summary>
    /// Darv: one burned draw per entry, shuffle, then a coin flip: true offers the first two plus
    /// <paramref name="extraOnTrue"/> (Dusty Tome), false offers the first three.
    /// </summary>
    public static GpuAncientStage Darv(ulong nameHash, IReadOnlyList<int> list, int extraOnTrue, int target)
    {
        var pos = target == extraOnTrue ? -1 : IndexOf(list, target);
        if (target != extraOnTrue && pos < 0) return Never(nameHash);

        return new GpuAncientStage
        {
            Kind = (int)GpuAncientKind.Darv,
            NameHash = nameHash,
            P0 = list.Count,
            P1 = pos,
        };
    }

    /// <summary>Vakuu: shuffle each list in turn and offer each one's first entry.</summary>
    public static GpuAncientStage ShuffleFirstOfEach(ulong nameHash, IReadOnlyList<IReadOnlyList<int>> lists, int target)
    {
        if (lists.Count != 3) throw new ArgumentException("three lists", nameof(lists));

        for (var l = 0; l < lists.Count; l++)
        {
            var pos = IndexOf(lists[l], target);
            if (pos < 0) continue;

            return new GpuAncientStage
            {
                Kind = (int)GpuAncientKind.ShuffleFirstOfEach,
                NameHash = nameHash,
                P0 = lists[0].Count,
                P1 = lists[1].Count,
                P2 = lists[2].Count,
                P3 = l,
                P4 = pos,
            };
        }

        return Never(nameHash);
    }

    /// <summary>The wanted list's size in a PickLists stage.</summary>
    private static int PrimarySize(in GpuAncientStage stage) => stage.P3 switch
    {
        0 => stage.P0,
        1 => stage.P1,
        _ => stage.P2
    };

    /// <summary>Adds an alternate version, unless it matches the stage's own or one already added.</summary>
    private static void AddAlt(ref GpuAncientStage stage, int size, int slot, int primarySize, int primarySlot)
    {
        if (size == primarySize && slot == primarySlot) return;
        if (stage.AltCount > 0 && stage.AltSize0 == size && stage.AltSlot0 == slot) return;
        if (stage.AltCount > 1 && stage.AltSize1 == size && stage.AltSlot1 == slot) return;
        if (stage.AltCount > 2 && stage.AltSize2 == size && stage.AltSlot2 == slot) return;

        switch (stage.AltCount)
        {
            case 0: stage.AltSize0 = size; stage.AltSlot0 = slot; break;
            case 1: stage.AltSize1 = size; stage.AltSlot1 = slot; break;
            case 2: stage.AltSize2 = size; stage.AltSlot2 = slot; break;
            default: throw new ArgumentException($"at most {GpuAncientStage.MaxAlts + 1} versions of a list");
        }

        stage.AltCount++;
    }

    private static GpuAncientStage Never(ulong nameHash) =>
        new() { Kind = (int)GpuAncientKind.Never, NameHash = nameHash };

    private static int SlotMask(IReadOnlyList<int> list, int target)
    {
        if (list.Count > 31) throw new ArgumentException("list too long for a slot mask");
        var mask = 0;
        for (var i = 0; i < list.Count; i++)
            if (list[i] == target) mask |= 1 << i;
        return mask;
    }

    private static int IndexOf(IReadOnlyList<int> list, int value)
    {
        for (var i = 0; i < list.Count; i++)
            if (list[i] == value) return i;
        return -1;
    }
}
