namespace StadiumBooking.Core.Patterns.Decorator;

/// <summary>
/// CONCRETE DECORATOR: aggiunge l'Assicurazione Annullamento (+12 € a biglietto).
/// </summary>
public class CancellationInsuranceDecorator : ITicketOrder
{
    private const decimal ExtraPerTicket = 12m;
    private readonly ITicketOrder _inner;

    public CancellationInsuranceDecorator(ITicketOrder inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public int Quantity => _inner.Quantity;
    public decimal GetUnitPrice() => _inner.GetUnitPrice() + ExtraPerTicket;
    public decimal GetTotalPrice() => GetUnitPrice() * Quantity;
    public string GetDescription() => $"{_inner.GetDescription()} + Assicurazione annullamento";
}
