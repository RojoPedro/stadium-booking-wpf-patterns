using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Strategy;

namespace StadiumBooking.Core.Patterns.Factory;

/// <summary>
/// CONCRETE CREATOR: Concerto Live (Parterre aperto al pubblico, Curva Sud ridotta per il palco).
/// </summary>
public class LiveConcertCreator : StadiumEventCreator
{
    public override EventType EventType => EventType.LiveConcert;
    protected override string DefaultTitle => "Concerto Live — World Tour";

    protected override IPricingStrategy CreatePricingStrategy() =>
        new LiveConcertPricingStrategy();

    protected override List<SectorState> CreateSectors() =>
    [
        new SectorState(SectorId.CurvaNord, "Curva Nord", totalCapacity: 140, isOpen: true, initialSoldSeats: 40),
        new SectorState(SectorId.CurvaSud, "Curva Sud (Retro Palco)", totalCapacity: 80, isOpen: true, initialSoldSeats: 20),
        new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", totalCapacity: 120, isOpen: true, initialSoldSeats: 65),
        new SectorState(SectorId.TribunaEst, "Tribuna Est", totalCapacity: 120, isOpen: true, initialSoldSeats: 50),
        new SectorState(SectorId.TribunaVip, "Tribuna VIP", totalCapacity: 40, isOpen: true, initialSoldSeats: 26),
        new SectorState(SectorId.Parterre, "Parterre / Campo", totalCapacity: 300, isOpen: true, initialSoldSeats: 215)
    ];
}
