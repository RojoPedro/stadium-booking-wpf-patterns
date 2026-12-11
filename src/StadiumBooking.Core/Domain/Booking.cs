namespace StadiumBooking.Core.Domain;

public record Booking(
    Guid Id,
    DateTime Timestamp,
    EventType EventType,
    string EventTitle,
    IReadOnlyList<CartItem> Items,
    decimal TotalAmount,
    int TotalTickets);
