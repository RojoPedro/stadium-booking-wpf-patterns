namespace StadiumBooking.Core.Patterns.Decorator;

/// <summary>
/// CONCRETE DECORATOR: aggiunge l'ingresso prioritario Fast Track (+8 € a biglietto).
/// </summary>
public class FastTrackDecorator : ITicketOrder
{
    private const decimal ExtraPerTicket = 8m;
    private readonly ITicketOrder _inner;

    public FastTrackDecorator(ITicketOrder inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public int Quantity => _inner.Quantity;
    public decimal GetUnitPrice() => _inner.GetUnitPrice() + ExtraPerTicket;
    public decimal GetTotalPrice() => GetUnitPrice() * Quantity;
    public string GetDescription() => $"{_inner.GetDescription()} + Fast Track";
}
