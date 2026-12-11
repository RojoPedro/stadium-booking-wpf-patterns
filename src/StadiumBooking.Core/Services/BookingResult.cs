using StadiumBooking.Core.Domain;

namespace StadiumBooking.Core.Services;

public record BookingResult(bool Success, string? ErrorMessage, Booking? Booking)
{
    public static BookingResult Ok(Booking? booking = null) => new(true, null, booking);
    public static BookingResult Fail(string errorMessage) => new(false, errorMessage, null);
}
