using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Strategy;

namespace StadiumBooking.Core.Patterns.Factory;

/// <summary>
/// CONCRETE CREATOR: Partita di campionato (Parterre/Campo chiuso, tutti gli altri settori aperti).
/// </summary>
public class ChampionshipMatchCreator : StadiumEventCreator
{
    public override EventType EventType => EventType.ChampionshipMatch;
    protected override string DefaultTitle => "Partita di Campionato — Serie A";

    protected override IPricingStrategy CreatePricingStrategy() =>
        new ChampionshipMatchPricingStrategy();

    protected override List<SectorState> CreateSectors() =>
    [
        new SectorState(SectorId.CurvaNord, "Curva Nord", totalCapacity: 200, isOpen: true, initialSoldSeats: 30),
        new SectorState(SectorId.CurvaSud, "Curva Sud", totalCapacity: 200, isOpen: true, initialSoldSeats: 45),
        new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", totalCapacity: 120, isOpen: true, initialSoldSeats: 25),
        new SectorState(SectorId.TribunaEst, "Tribuna Est", totalCapacity: 120, isOpen: true, initialSoldSeats: 20),
        new SectorState(SectorId.TribunaVip, "Tribuna VIP", totalCapacity: 40, isOpen: true, initialSoldSeats: 10),
        new SectorState(SectorId.Parterre, "Parterre / Campo", totalCapacity: 0, isOpen: false)
    ];
}
