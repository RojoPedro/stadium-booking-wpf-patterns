using System.Collections.ObjectModel;
using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Services;
using StadiumBooking.Wpf.Infrastructure;

namespace StadiumBooking.Wpf.ViewModels;

public class MainViewModel : ViewModelBase, IDisposable
{
    private readonly BookingManager _bookingManager;
    private EventType _activeEventType;
    private bool _disposed;

    public ObservableCollection<SectorViewModel> Sectors { get; } = [];
    public BookingPanelViewModel BookingPanel { get; }
    public CartViewModel Cart { get; }
    public StatsViewModel Stats { get; }
    public ActivityLogViewModel ActivityLog { get; }

    public EventType ActiveEventType
    {
        get => _activeEventType;
        private set
        {
            if (SetProperty(ref _activeEventType, value))
            {
                OnPropertyChanged(nameof(IsChampionshipActive));
                OnPropertyChanged(nameof(IsConcertActive));
                OnPropertyChanged(nameof(IsDerbyActive));
            }
        }
    }

    public bool IsChampionshipActive => ActiveEventType == EventType.ChampionshipMatch;
    public bool IsConcertActive => ActiveEventType == EventType.LiveConcert;
    public bool IsDerbyActive => ActiveEventType == EventType.DerbyFinal;

    public RelayCommand SelectEventCommand { get; }

    public MainViewModel(
        BookingManager bookingManager,
        BookingPanelViewModel bookingPanel,
        CartViewModel cart,
        StatsViewModel stats,
        ActivityLogViewModel activityLog)
    {
        _bookingManager = bookingManager;
        BookingPanel = bookingPanel;
        Cart = cart;
        Stats = stats;
        ActivityLog = activityLog;

        SelectEventCommand = new RelayCommand(param =>
        {
            if (param is EventType type)
                _bookingManager.SelectEvent(type);
        });

        _bookingManager.ActiveEventChanged += OnActiveEventChanged;
        _bookingManager.BookingConfirmed += OnBookingConfirmed;

        LoadActiveEventSectors();
    }

    public void SelectSector(SectorId sectorId)
    {
        SectorViewModel? chosen = null;
        foreach (var sector in Sectors)
        {
            bool match = sector.SectorId == sectorId;
            sector.IsSelected = match;
            if (match) chosen = sector;
        }

        BookingPanel.SelectedSector = chosen;
    }

    private void OnActiveEventChanged(StadiumEvent _)
    {
        LoadActiveEventSectors();
    }

    private void OnBookingConfirmed(Booking _)
    {
        RefreshSectorStates();
        BookingPanel.RefreshSelectedSector();
    }

    private void LoadActiveEventSectors()
    {
        var active = _bookingManager.ActiveEvent;
        ActiveEventType = active.Type;

        Sectors.Clear();
        foreach (var sector in active.Sectors)
        {
            decimal price = active.GetUnitPrice(sector.Id);
            Sectors.Add(new SectorViewModel(sector, price));
        }

        var firstOpen = Sectors.FirstOrDefault(s => s.IsOpen);
        if (firstOpen is not null)
            SelectSector(firstOpen.SectorId);
        else
            BookingPanel.SelectedSector = null;
    }

    private void RefreshSectorStates()
    {
        var active = _bookingManager.ActiveEvent;
        foreach (var vm in Sectors)
        {
            var state = active.GetSector(vm.SectorId);
            decimal price = active.GetUnitPrice(vm.SectorId);
            vm.Refresh(state, price);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _bookingManager.ActiveEventChanged -= OnActiveEventChanged;
        _bookingManager.BookingConfirmed -= OnBookingConfirmed;
        Cart.Dispose();
        Stats.Dispose();
        ActivityLog.Dispose();
        _disposed = true;
    }
}
