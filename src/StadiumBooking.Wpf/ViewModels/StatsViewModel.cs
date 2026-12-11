using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Services;
using StadiumBooking.Wpf.Infrastructure;

namespace StadiumBooking.Wpf.ViewModels;

/// <summary>
/// OBSERVER PATTERN (Subscriber):
/// Ascolta BookingManager per aggiornare in tempo reale incassi, biglietti venduti e occupazione.
/// Implementa IDisposable per fare "-=" ed evitare memory leak!
/// </summary>
public class StatsViewModel : ViewModelBase, IDisposable
{
    private readonly BookingManager _bookingManager;
    private decimal _totalRevenue;
    private int _totalTicketsSold;
    private double _occupancyPercentage;
    private string _activeStrategyName = string.Empty;
    private string _eventTitle = string.Empty;
    private string _eventDateDisplay = string.Empty;
    private bool _disposed;

    public decimal TotalRevenue { get => _totalRevenue; private set => SetProperty(ref _totalRevenue, value); }
    public int TotalTicketsSold { get => _totalTicketsSold; private set => SetProperty(ref _totalTicketsSold, value); }
    public double OccupancyPercentage { get => _occupancyPercentage; private set => SetProperty(ref _occupancyPercentage, value); }
    public string ActiveStrategyName { get => _activeStrategyName; private set => SetProperty(ref _activeStrategyName, value); }
    public string EventTitle { get => _eventTitle; private set => SetProperty(ref _eventTitle, value); }
    public string EventDateDisplay { get => _eventDateDisplay; private set => SetProperty(ref _eventDateDisplay, value); }

    public StatsViewModel(BookingManager bookingManager)
    {
        _bookingManager = bookingManager ?? throw new ArgumentNullException(nameof(bookingManager));

        _bookingManager.BookingConfirmed += OnBookingConfirmed;
        _bookingManager.ActiveEventChanged += OnActiveEventChanged;

        RefreshStats();
    }

    private void OnBookingConfirmed(Booking _) => RefreshStats();
    private void OnActiveEventChanged(StadiumEvent _) => RefreshStats();

    private void RefreshStats()
    {
        var active = _bookingManager.ActiveEvent;
        EventTitle = active.Title;
        EventDateDisplay = active.Date.ToString("dd MMM yyyy");
        ActiveStrategyName = active.PricingStrategy.StrategyName;
        TotalRevenue = _bookingManager.GetTotalRevenueForActiveEvent();
        TotalTicketsSold = _bookingManager.GetTotalSoldSeatsForActiveEvent();
        OccupancyPercentage = _bookingManager.GetOccupancyPercentageForActiveEvent();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _bookingManager.BookingConfirmed -= OnBookingConfirmed;
        _bookingManager.ActiveEventChanged -= OnActiveEventChanged;
        _disposed = true;
    }
}
