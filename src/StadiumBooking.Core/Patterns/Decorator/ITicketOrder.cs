namespace StadiumBooking.Core.Patterns.Decorator;

/// <summary>
/// DECORATOR PATTERN (Interfaccia Component):
/// Rappresenta un ordine di biglietti che può essere "avvolto" dinamicamente
/// con extra opzionali (assicurazione, fast track, lounge VIP).
/// </summary>
public interface ITicketOrder
{
    int Quantity { get; }
    decimal GetUnitPrice();
    decimal GetTotalPrice();
    string GetDescription();
}
