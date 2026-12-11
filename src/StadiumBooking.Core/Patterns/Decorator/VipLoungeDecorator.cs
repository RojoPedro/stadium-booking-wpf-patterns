namespace StadiumBooking.Core.Patterns.Decorator;

/// <summary>
/// CONCRETE DECORATOR: aggiunge l'accesso Lounge VIP pre-evento (+35 € a biglietto).
/// </summary>
public class VipLoungeDecorator : ITicketOrder
{
    private const decimal ExtraPerTicket = 35m;
    private readonly ITicketOrder _inner;

    public VipLoungeDecorator(ITicketOrder inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public int Quantity => _inner.Quantity;
    public decimal GetUnitPrice() => _inner.GetUnitPrice() + ExtraPerTicket;
    public decimal GetTotalPrice() => GetUnitPrice() * Quantity;
    public string GetDescription() => $"{_inner.GetDescription()} + Lounge VIP";
}
