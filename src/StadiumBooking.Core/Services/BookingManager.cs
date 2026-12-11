using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Decorator;
using StadiumBooking.Core.Patterns.Factory;

namespace StadiumBooking.Core.Services;

/// <summary>
/// SERVIZIO APPLICATIVO + OBSERVER PATTERN (Subject):
/// Gestisce gli eventi dello stadio, il carrello, il checkout anti-overbooking
/// e notifica in modo disaccoppiato tutti i moduli iscritti tramite eventi C# nativi.
/// </summary>
public class BookingManager
{
    private readonly List<StadiumEvent> _events;
    private readonly List<CartItem> _cartItems = [];
    private readonly List<Booking> _bookings = [];

    public IReadOnlyList<StadiumEvent> Events => _events;
    public StadiumEvent ActiveEvent { get; private set; }
    public IReadOnlyList<CartItem> CartItems => _cartItems;
    public decimal CartTotal => _cartItems.Sum(i => i.Order.GetTotalPrice());

    // <-- OBSERVER PATTERN in C# idiomatico (event Action<...>?)
    public event Action<StadiumEvent>? ActiveEventChanged;
    public event Action? CartChanged;
    public event Action<Booking>? BookingConfirmed;

    public BookingManager(EventCreatorFactory creatorFactory)
    {
        if (creatorFactory is null)
            throw new ArgumentNullException(nameof(creatorFactory));

        DateTime baseDate = DateTime.Today.AddDays(7);

        _events =
        [
            creatorFactory.GetCreator(EventType.ChampionshipMatch).CreateEvent(baseDate),
            creatorFactory.GetCreator(EventType.LiveConcert).CreateEvent(baseDate.AddDays(14)),
            creatorFactory.GetCreator(EventType.DerbyFinal).CreateEvent(baseDate.AddDays(28))
        ];

        ActiveEvent = _events[0];
    }

    public void SelectEvent(EventType eventType)
    {
        var target = _events.FirstOrDefault(e => e.Type == eventType)
            ?? throw new KeyNotFoundException($"Evento '{eventType}' non trovato.");

        if (ReferenceEquals(target, ActiveEvent))
            return;

        ActiveEvent = target;

        bool hadCartItems = _cartItems.Count > 0;
        _cartItems.Clear();

        ActiveEventChanged?.Invoke(ActiveEvent);
        if (hadCartItems)
            CartChanged?.Invoke();
    }

    public BookingResult AddToCart(SectorId sectorId, ITicketOrder order)
    {
        if (order is null)
            return BookingResult.Fail("Ordine non valido.");

        var sector = ActiveEvent.GetSector(sectorId);

        if (!sector.IsOpen)
            return BookingResult.Fail($"Il settore '{sector.Name}' è chiuso per questo evento.");

        int alreadyReservedInCart = _cartItems
            .Where(i => i.SectorId == sectorId)
            .Sum(i => i.Order.Quantity);

        if (alreadyReservedInCart + order.Quantity > sector.AvailableSeats)
        {
            int remainingBookable = Math.Max(0, sector.AvailableSeats - alreadyReservedInCart);
            return BookingResult.Fail(
                $"Posti insufficienti in '{sector.Name}': disponibili {sector.AvailableSeats}, già nel carrello {alreadyReservedInCart} (puoi aggiungerne al massimo {remainingBookable}).");
        }

        _cartItems.Add(new CartItem(Guid.NewGuid(), sector.Id, sector.Name, order));
        CartChanged?.Invoke();

        return BookingResult.Ok();
    }

    public bool RemoveFromCart(Guid cartItemId)
    {
        int removed = _cartItems.RemoveAll(i => i.Id == cartItemId);
        if (removed > 0)
        {
            CartChanged?.Invoke();
            return true;
        }
        return false;
    }

    public BookingResult Checkout()
    {
        if (_cartItems.Count == 0)
            return BookingResult.Fail("Il carrello è vuoto: aggiungi almeno un settore prima di procedere.");

        // 1. Validazione aggregata anti-overbooking prima di modificare qualsiasi stato
        var requestedBySector = _cartItems
            .GroupBy(i => i.SectorId)
            .Select(g => new { SectorId = g.Key, TotalQty = g.Sum(x => x.Order.Quantity) })
            .ToList();

        foreach (var group in requestedBySector)
        {
            var sector = ActiveEvent.GetSector(group.SectorId);
            if (!sector.IsOpen)
                return BookingResult.Fail($"Il settore '{sector.Name}' è chiuso.");
            if (group.TotalQty > sector.AvailableSeats)
                return BookingResult.Fail($"Overbooking bloccato su '{sector.Name}': richiesti {group.TotalQty}, disponibili {sector.AvailableSeats}.");
        }

        // 2. Scala i posti venduti
        foreach (var group in requestedBySector)
        {
            ActiveEvent.GetSector(group.SectorId).RegisterSoldSeats(group.TotalQty);
        }

        // 3. Crea ricevuta Booking immutabile e svuota il carrello
        var itemsSnapshot = _cartItems.ToList();
        var booking = new Booking(
            Id: Guid.NewGuid(),
            Timestamp: DateTime.Now,
            EventType: ActiveEvent.Type,
            EventTitle: ActiveEvent.Title,
            Items: itemsSnapshot,
            TotalAmount: itemsSnapshot.Sum(i => i.Order.GetTotalPrice()),
            TotalTickets: itemsSnapshot.Sum(i => i.Order.Quantity));

        _bookings.Add(booking);
        _cartItems.Clear();

        // 4. Notifica tutti gli Observer (Vista 3D, Statistiche, Registro Attività, Carrello)
        CartChanged?.Invoke();
        BookingConfirmed?.Invoke(booking);

        return BookingResult.Ok(booking);
    }

    public IReadOnlyList<Booking> GetBookingsForActiveEvent() =>
        _bookings.Where(b => b.EventType == ActiveEvent.Type).ToList();

    public decimal GetTotalRevenueForActiveEvent() =>
        _bookings.Where(b => b.EventType == ActiveEvent.Type).Sum(b => b.TotalAmount);

    public int GetTotalSoldSeatsForActiveEvent() =>
        ActiveEvent.Sectors.Where(s => s.IsOpen).Sum(s => s.SoldSeats);

    public double GetOccupancyPercentageForActiveEvent()
    {
        int totalOpenCapacity = ActiveEvent.Sectors.Where(s => s.IsOpen).Sum(s => s.TotalCapacity);
        if (totalOpenCapacity <= 0)
            return 0.0;

        int totalSold = GetTotalSoldSeatsForActiveEvent();
        return Math.Round((double)totalSold / totalOpenCapacity * 100.0, 1);
    }
}
