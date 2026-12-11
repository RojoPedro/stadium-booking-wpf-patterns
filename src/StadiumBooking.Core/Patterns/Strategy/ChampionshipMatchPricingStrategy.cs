using StadiumBooking.Core.Domain;

namespace StadiumBooking.Core.Patterns.Strategy;

/// <summary>
/// CONCRETE STRATEGY: Tariffe standard per una partita di campionato.
/// </summary>
public class ChampionshipMatchPricingStrategy : IPricingStrategy
{
    public string StrategyName => "Tariffa Campionato";

    public decimal CalculateUnitPrice(SectorState sector)
    {
        if (!sector.IsOpen)
            return 0m;

        return GetBasePrice(sector.Id);
    }

    internal static decimal GetBasePrice(SectorId sectorId) => sectorId switch
    {
        SectorId.CurvaNord => 25m,
        SectorId.CurvaSud => 25m,
        SectorId.TribunaEst => 45m,
        SectorId.TribunaOvest => 60m,
        SectorId.TribunaVip => 120m,
        SectorId.Parterre => 0m,
        _ => throw new ArgumentOutOfRangeException(nameof(sectorId))
    };
}
