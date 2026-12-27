using FilterTheSpire2.Code.SeedSearcher;

namespace FilterTheSpire2.Code.Filters;

public interface IFilter
{
    public bool IsSeedValid(SeedSearchRequest request, string seed);
}