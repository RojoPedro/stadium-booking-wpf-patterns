using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Strategy;

namespace StadiumBooking.Core.Patterns.Factory;

/// <summary>
/// CONCRETE CREATOR: Finale / Derby con forte prevendita iniziale per mostrare
/// colori misti di occupazione e scatto del surge pricing.
/// </summary>
public class DerbyFinalCreator : StadiumEventCreator
{
    public override EventType EventType => EventType.DerbyFinal;
    protected override string DefaultTitle => "Finale / Derby della Città";

    protected override IPricingStrategy CreatePricingStrategy() =>
        new DerbyFinalPricingStrategy();

    protected override List<SectorState> CreateSectors() =>
    [
        new SectorState(SectorId.CurvaNord, "Curva Nord", totalCapacity: 200, isOpen: true, initialSoldSeats: 80),
        new SectorState(SectorId.CurvaSud, "Curva Sud", totalCapacity: 200, isOpen: true, initialSoldSeats: 165),
        new SectorState(SectorId.TribunaOvest, "Tribuna Ovest", totalCapacity: 120, isOpen: true, initialSoldSeats: 75),
        new SectorState(SectorId.TribunaEst, "Tribuna Est", totalCapacity: 120, isOpen: true, initialSoldSeats: 40),
        new SectorState(SectorId.TribunaVip, "Tribuna VIP", totalCapacity: 40, isOpen: true, initialSoldSeats: 35),
        new SectorState(SectorId.Parterre, "Parterre / Campo", totalCapacity: 0, isOpen: false)
    ];
}
