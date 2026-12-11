using StadiumBooking.Core.Patterns.Strategy;

namespace StadiumBooking.Core.Domain;

/// <summary>
/// Rappresenta un evento in programma nello stadio (es. Partita, Concerto, Finale).
/// È il Context che utilizza una IPricingStrategy per calcolare i prezzi dinamici dei settori.
/// </summary>
public class StadiumEvent
{
    private readonly Dictionary<SectorId, SectorState> _sectorsById;

    public Guid Id { get; }
    public string Title { get; }
    public EventType Type { get; }
    public DateTime Date { get; }
    public IPricingStrategy PricingStrategy { get; }
    public IReadOnlyList<SectorState> Sectors { get; }

    public StadiumEvent(
        Guid id,
        string title,
        EventType type,
        DateTime date,
        IPricingStrategy pricingStrategy,
        IEnumerable<SectorState> sectors)
    {
        Id = id;
        Title = title;
        Type = type;
        Date = date;
        PricingStrategy = pricingStrategy ?? throw new ArgumentNullException(nameof(pricingStrategy));

        var sectorList = sectors?.ToList() ?? throw new ArgumentNullException(nameof(sectors));
        Sectors = sectorList;
        _sectorsById = sectorList.ToDictionary(s => s.Id);
    }

    public SectorState GetSector(SectorId sectorId)
    {
        if (!_sectorsById.TryGetValue(sectorId, out var sector))
            throw new KeyNotFoundException($"Settore '{sectorId}' non trovato nell'evento '{Title}'.");

        return sector;
    }

    public decimal GetUnitPrice(SectorId sectorId)
    {
        var sector = GetSector(sectorId);
        return PricingStrategy.CalculateUnitPrice(sector);
    }
}
