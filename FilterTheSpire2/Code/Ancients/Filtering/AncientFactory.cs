using FilterTheSpire2.Code.Ancients.Config;
using MegaCrit.Sts2.Core.Models;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public static class AncientFactory
{
    /// <summary>
    /// Gets the correct Ancient and uses their GenerateInitialOptions logic
    /// </summary>
    /// <param name="ancient"></param>
    /// <param name="actNum">This is used for the multi-act ancients, such as Darv</param>
    /// <param name="conditions">What to assume about conditional relics; null assumes every condition met.</param>
    /// <returns></returns>
    /// <exception cref="NotSupportedException"></exception>
    public static AbstractAncient GetAncient(Ancient ancient, int actNum, AncientConditionSettings? conditions = null)
    {
        var model = Create(ancient, actNum);
        if (conditions != null)
        {
            model.Conditions = conditions;
        }

        return model;
    }

    private static AbstractAncient Create(Ancient ancient, int actNum)
    {
        return ancient switch
        {
            Ancient.Neow => new Neow(),
            Ancient.Orobas => new Orobas(),
            Ancient.Pael => new Pael(),
            Ancient.Tezcatara => new Tezcatara(),
            Ancient.Darv => new Darv(actNum),
            Ancient.Nonupeipe => new Nonupeipe(),
            Ancient.Tanx => new Tanx(),
            Ancient.Vakuu => new Vakuu(),
            Ancient.Any => throw new NotSupportedException("Unsupported Ancient type"),
            _ => throw new NotSupportedException("Unsupported Ancient type")
        };
    }
}