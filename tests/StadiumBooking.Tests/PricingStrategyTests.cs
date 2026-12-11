using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Strategy;

namespace StadiumBooking.Tests;

public class PricingStrategyTests
{
    [Fact]
    public void ChampionshipStrategy_ReturnsExpectedBasePrices_AndZeroForClosedParterre()
    {
        var strategy = new ChampionshipMatchPricingStrategy();

        Assert.Equal(25m, strategy.CalculateUnitPrice(new SectorState(SectorId.CurvaNord, "Curva Nord", 200, isOpen: true)));
        Assert.Equal(25m, strategy.CalculateUnitPrice(new SectorState(SectorId.CurvaSud, "Curva Sud", 200, isOpen: true)));
        Assert.Equal(45m, strategy.CalculateUnitPrice(new SectorState(SectorId.TribunaEst, "Tribuna Est", 120, isOpen: true)));
        Assert.Equal(60m, strategy.CalculateUnitPrice(new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", 120, isOpen: true)));
        Assert.Equal(120m, strategy.CalculateUnitPrice(new SectorState(SectorId.TribunaVip, "Tribuna VIP", 40, isOpen: true)));
        Assert.Equal(0m, strategy.CalculateUnitPrice(new SectorState(SectorId.Parterre, "Parterre", 0, isOpen: false)));
    }

    [Fact]
    public void LiveConcertStrategy_Applies10PercentSurge_WhenAvailabilityBelow30Percent()
    {
        var strategy = new LiveConcertPricingStrategy();
        var plenty = new SectorState(SectorId.Parterre, "Parterre", 100, isOpen: true, initialSoldSeats: 20);
        var scarce = new SectorState(SectorId.Parterre, "Parterre", 100, isOpen: true, initialSoldSeats: 75);

        Assert.Equal(85m, strategy.CalculateUnitPrice(plenty));
        Assert.Equal(93.50m, strategy.CalculateUnitPrice(scarce));
    }

    [Fact]
    public void DerbyFinalStrategy_Applies150PercentBase_And20PercentSurgeBelow20PercentAvailability()
    {
        var strategy = new DerbyFinalPricingStrategy();
        var normal = new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", 100, isOpen: true, initialSoldSeats: 50);
        var almostSoldOut = new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", 100, isOpen: true, initialSoldSeats: 85);

        Assert.Equal(90m, strategy.CalculateUnitPrice(normal));        // 60 * 1.5
        Assert.Equal(108m, strategy.CalculateUnitPrice(almostSoldOut)); // 90 * 1.2
    }

    [Fact]
    public void ZeroCapacitySector_DoesNotThrowDivideByZero()
    {
        var closed = new SectorState(SectorId.Parterre, "Parterre", 0, isOpen: false);

        Assert.Equal(0m, closed.AvailabilityRatio);
        Assert.Equal(0m, new DerbyFinalPricingStrategy().CalculateUnitPrice(closed));
        Assert.Equal(0m, new LiveConcertPricingStrategy().CalculateUnitPrice(closed));
    }
}
