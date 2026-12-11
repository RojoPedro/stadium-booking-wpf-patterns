namespace StadiumBooking.Core.Domain;

/// <summary>
/// Stato corrente di un singolo blocco/settore dello stadio per uno specifico evento.
/// </summary>
public class SectorState
{
    public SectorId Id { get; }
    public string Name { get; }
    public int TotalCapacity { get; }
    public bool IsOpen { get; }
    public int SoldSeats { get; private set; }

    public int AvailableSeats => IsOpen ? Math.Max(0, TotalCapacity - SoldSeats) : 0;

    public decimal AvailabilityRatio =>
        !IsOpen || TotalCapacity <= 0
            ? 0m
            : (decimal)AvailableSeats / TotalCapacity;

    public SectorState(
        SectorId id,
        string name,
        int totalCapacity,
        bool isOpen,
        int initialSoldSeats = 0)
    {
        if (totalCapacity < 0)
            throw new ArgumentOutOfRangeException(nameof(totalCapacity), "La capienza non può essere negativa.");
        if (initialSoldSeats < 0 || initialSoldSeats > totalCapacity)
            throw new ArgumentOutOfRangeException(nameof(initialSoldSeats), "I posti venduti iniziali non sono validi.");

        Id = id;
        Name = name;
        TotalCapacity = totalCapacity;
        IsOpen = isOpen;
        SoldSeats = isOpen ? initialSoldSeats : 0;
    }

    public void RegisterSoldSeats(int quantity)
    {
        if (!IsOpen)
            throw new InvalidOperationException($"Il settore '{Name}' è chiuso per questo evento.");
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "La quantità deve essere positiva.");
        if (quantity > AvailableSeats)
            throw new InvalidOperationException($"Posti insufficienti in '{Name}': richiesti {quantity}, disponibili {AvailableSeats}.");

        SoldSeats += quantity;
    }
}
