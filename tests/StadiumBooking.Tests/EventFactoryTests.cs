using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Factory;
using StadiumBooking.Core.Patterns.Strategy;

namespace StadiumBooking.Tests;

public class EventFactoryTests
{
    [Fact]
    public void ChampionshipCreator_ClosesParterre_AndUsesChampionshipStrategy()
    {
        var ev = new ChampionshipMatchCreator().CreateEvent(new DateTime(2026, 5, 10));

        Assert.Equal(EventType.ChampionshipMatch, ev.Type);
        Assert.IsType<ChampionshipMatchPricingStrategy>(ev.PricingStrategy);
        Assert.Equal(6, ev.Sectors.Count);
        Assert.False(ev.GetSector(SectorId.Parterre).IsOpen);
        Assert.True(ev.GetSector(SectorId.CurvaNord).IsOpen);
    }

    [Fact]
    public void LiveConcertCreator_OpensParterre_AndUsesConcertStrategy()
    {
        var ev = new LiveConcertCreator().CreateEvent(new DateTime(2026, 6, 20));

        Assert.IsType<LiveConcertPricingStrategy>(ev.PricingStrategy);
        Assert.True(ev.GetSector(SectorId.Parterre).IsOpen);
        Assert.True(ev.GetSector(SectorId.Parterre).AvailableSeats > 0);
    }

    [Fact]
    public void DerbyFinalCreator_SeedsPresoldSeats_AndClosesParterre()
    {
        var ev = new DerbyFinalCreator().CreateEvent(new DateTime(2026, 7, 1));

        Assert.IsType<DerbyFinalPricingStrategy>(ev.PricingStrategy);
        Assert.False(ev.GetSector(SectorId.Parterre).IsOpen);
        Assert.Contains(ev.Sectors, s => s.IsOpen && s.SoldSeats > 0);
    }

    [Fact]
    public void EventCreatorFactory_MapsAllEventTypes_AndThrowsOnUnknown()
    {
        var factory = new EventCreatorFactory();

        Assert.IsType<ChampionshipMatchCreator>(factory.GetCreator(EventType.ChampionshipMatch));
        Assert.IsType<LiveConcertCreator>(factory.GetCreator(EventType.LiveConcert));
        Assert.IsType<DerbyFinalCreator>(factory.GetCreator(EventType.DerbyFinal));
        Assert.Throws<ArgumentOutOfRangeException>(() => factory.GetCreator((EventType)999));
    }
}
