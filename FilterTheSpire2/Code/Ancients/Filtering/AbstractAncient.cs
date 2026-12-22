using FilterTheSpire2.Code.Ancients.Config;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public abstract class AbstractAncient
{
    protected string? Id;

    /// <summary>
    /// What to assume about the mid-run conditions that add relics to this ancient's pools.
    /// Defaults to every condition met.
    /// </summary>
    public AncientConditionSettings Conditions { get; set; } = AncientConditionSettings.Default;

    public abstract bool CheckOptions(ulong seed, Enum? relic);
}
