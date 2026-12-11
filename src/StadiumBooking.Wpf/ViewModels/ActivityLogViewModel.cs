using System.Collections.ObjectModel;
using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Services;
using StadiumBooking.Wpf.Infrastructure;

namespace StadiumBooking.Wpf.ViewModels;

/// <summary>
/// OBSERVER PATTERN (Subscriber):
/// Registra in tempo reale gli eventi emessi da BookingManager.
/// Implementa IDisposable per disiscriversi (-=) alla chiusura dell'app.
/// </summary>
public class ActivityLogViewModel : ViewModelBase, IDisposable
{
    private readonly BookingManager _bookingManager;
    private bool _disposed;

    public ObservableCollection<string> Entries { get; } = [];

    public ActivityLogViewModel(BookingManager bookingManager)
    {
        _bookingManager = bookingManager ?? throw new ArgumentNullException(nameof(bookingManager));

        _bookingManager.ActiveEventChanged += OnActiveEventChanged;
        _bookingManager.BookingConfirmed += OnBookingConfirmed;

        AddEntry($"Avviato evento: {_bookingManager.ActiveEvent.Title} ({_bookingManager.ActiveEvent.PricingStrategy.StrategyName})");
    }

    private void OnActiveEventChanged(StadiumEvent ev)
    {
        AddEntry($"Cambio evento → {ev.Title} | Strategy attiva: {ev.PricingStrategy.StrategyName}");
    }

    private void OnBookingConfirmed(Booking booking)
    {
        string code = booking.Id.ToString()[..6].ToUpperInvariant();
        AddEntry($"Prenotazione #{code} confermata: {booking.TotalTickets} biglietti — Totale {booking.TotalAmount:N2} € ({booking.EventTitle})");
    }

    private void AddEntry(string message)
    {
        Entries.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _bookingManager.ActiveEventChanged -= OnActiveEventChanged;
        _bookingManager.BookingConfirmed -= OnBookingConfirmed;
        _disposed = true;
    }
}
