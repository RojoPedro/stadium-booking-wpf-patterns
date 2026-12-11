using StadiumBooking.Core.Patterns.Decorator;

namespace StadiumBooking.Core.Domain;

public record CartItem(
    Guid Id,
    SectorId SectorId,
    string SectorName,
    ITicketOrder Order);
