using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Strategy;

namespace StadiumBooking.Core.Patterns.Factory;

/// <summary>
/// FACTORY METHOD PATTERN (Creator astratto):
/// Assemblea uno StadiumEvent delegando alle sottoclassi la scelta della IPricingStrategy
/// e della configurazione dei settori aperti/capienze.
/// </summary>
public abstract class StadiumEventCreator
{
    public abstract EventType EventType { get; }
    protected abstract string DefaultTitle { get; }

    // <-- I Factory Methods: le sottoclassi riempiono questi "buchi"
    protected abstract IPricingStrategy CreatePricingStrategy();
    protected abstract List<SectorState> CreateSectors();

    public StadiumEvent CreateEvent(DateTime date)
    {
        IPricingStrategy strategy = CreatePricingStrategy();
        List<SectorState> sectors = CreateSectors();

        return new StadiumEvent(
            id: Guid.NewGuid(),
            title: DefaultTitle,
            type: EventType,
            date: date,
            pricingStrategy: strategy,
            sectors: sectors);
    }
}
