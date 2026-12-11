using StadiumBooking.Core.Domain;

namespace StadiumBooking.Core.Patterns.Strategy;

/// <summary>
/// CONCRETE STRATEGY: Tariffe per concerto live.
/// Il Parterre è aperto e richiesto; sotto il 30% di posti liberi scatta un +10%.
/// </summary>
public class LiveConcertPricingStrategy : IPricingStrategy
{
    public string StrategyName => "Tariffa Concerto Live (+10% < 30% posti)";

    public decimal CalculateUnitPrice(SectorState sector)
    {
        if (!sector.IsOpen)
            return 0m;

        decimal basePrice = sector.Id switch
        {
            SectorId.Parterre => 85m,
            SectorId.TribunaVip => 140m,
            SectorId.TribunaOvest => 70m,
            SectorId.TribunaEst => 70m,
            SectorId.CurvaNord => 40m,
            SectorId.CurvaSud => 40m,
            _ => throw new ArgumentOutOfRangeException(nameof(sector.Id))
        };

        if (sector.AvailabilityRatio < 0.30m)
            return Math.Round(basePrice * 1.10m, 2);

        return basePrice;
    }
}
