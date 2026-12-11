namespace StadiumBooking.Core.Patterns.Decorator;

/// <summary>
/// CONCRETE COMPONENT: il "cuore" della matrioska, cioè il biglietto base senza extra.
/// </summary>
public class BaseTicketOrder : ITicketOrder
{
    private readonly string _sectorName;
    private readonly decimal _baseUnitPrice;

    public int Quantity { get; }

    public BaseTicketOrder(string sectorName, decimal baseUnitPrice, int quantity)
    {
        if (string.IsNullOrWhiteSpace(sectorName))
            throw new ArgumentException("Il nome del settore è obbligatorio.", nameof(sectorName));
        if (baseUnitPrice < 0m)
            throw new ArgumentOutOfRangeException(nameof(baseUnitPrice), "Il prezzo base non può essere negativo.");
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "La quantità deve essere almeno 1.");

        _sectorName = sectorName;
        _baseUnitPrice = baseUnitPrice;
        Quantity = quantity;
    }

    public decimal GetUnitPrice() => _baseUnitPrice;
    public decimal GetTotalPrice() => _baseUnitPrice * Quantity;
    public string GetDescription() => $"{_sectorName} x{Quantity}";
}
