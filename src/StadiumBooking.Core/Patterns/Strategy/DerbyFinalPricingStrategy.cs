using StadiumBooking.Core.Domain;

namespace StadiumBooking.Core.Patterns.Strategy;

/// <summary>
/// CONCRETE STRATEGY: Tariffe per Finale / Derby.
/// Base maggiorata del 50% rispetto al campionato + surge pricing (+20%) quando resta meno del 20% dei posti.
/// </summary>
public class DerbyFinalPricingStrategy : IPricingStrategy
{
    public string StrategyName => "Tariffa Finale / Derby (1.5x, +20% < 20% posti)";

    public decimal CalculateUnitPrice(SectorState sector)
    {
        if (!sector.IsOpen)
            return 0m;

        decimal basePrice = ChampionshipMatchPricingStrategy.GetBasePrice(sector.Id) * 1.5m;

        if (sector.AvailabilityRatio < 0.20m)
            return Math.Round(basePrice * 1.20m, 2);

        return Math.Round(basePrice, 2);
    }
}
