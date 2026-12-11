using StadiumBooking.Core.Domain;
using StadiumBooking.Wpf.Infrastructure;

namespace StadiumBooking.Wpf.ViewModels;

public enum SectorOccupancyBand
{
    Closed,
    HighAvailability,   // > 50% liberi (Verde)
    MediumAvailability, // 15% - 50% liberi (Giallo/Ambra)
    LowOrSoldOut        // < 15% o esaurito (Rosso)
}

public class SectorViewModel : ViewModelBase
{
    private string _name = string.Empty;
    private int _totalCapacity;
    private int _availableSeats;
    private int _soldSeats;
    private bool _isOpen;
    private decimal _unitPrice;
    private bool _isSelected;
    private SectorOccupancyBand _occupancyBand;
    private string _statusLabel = string.Empty;

    public SectorId SectorId { get; }

    public string Name { get => _name; private set => SetProperty(ref _name, value); }
    public int TotalCapacity { get => _totalCapacity; private set => SetProperty(ref _totalCapacity, value); }
    public int AvailableSeats { get => _availableSeats; private set => SetProperty(ref _availableSeats, value); }
    public int SoldSeats { get => _soldSeats; private set => SetProperty(ref _soldSeats, value); }
    public bool IsOpen { get => _isOpen; private set => SetProperty(ref _isOpen, value); }
    public decimal UnitPrice { get => _unitPrice; private set => SetProperty(ref _unitPrice, value); }
    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
    public SectorOccupancyBand OccupancyBand { get => _occupancyBand; private set => SetProperty(ref _occupancyBand, value); }
    public string StatusLabel { get => _statusLabel; private set => SetProperty(ref _statusLabel, value); }

    public string AvailabilityDisplay => IsOpen ? $"{AvailableSeats} / {TotalCapacity} liberi" : "Settore chiuso";
    public string PriceDisplay => IsOpen ? $"{UnitPrice:N2} €" : "Non disponibile";

    public SectorViewModel(SectorState state, decimal unitPrice)
    {
        SectorId = state.Id;
        Refresh(state, unitPrice);
    }

    public void Refresh(SectorState state, decimal unitPrice)
    {
        Name = state.Name;
        TotalCapacity = state.TotalCapacity;
        AvailableSeats = state.AvailableSeats;
        SoldSeats = state.SoldSeats;
        IsOpen = state.IsOpen;
        UnitPrice = unitPrice;

        if (!state.IsOpen)
        {
            OccupancyBand = SectorOccupancyBand.Closed;
            StatusLabel = "Chiuso per questo evento";
        }
        else if (state.AvailableSeats == 0)
        {
            OccupancyBand = SectorOccupancyBand.LowOrSoldOut;
            StatusLabel = "Esaurito";
        }
        else if (state.AvailabilityRatio < 0.15m)
        {
            OccupancyBand = SectorOccupancyBand.LowOrSoldOut;
            StatusLabel = "Ultimi posti!";
        }
        else if (state.AvailabilityRatio <= 0.50m)
        {
            OccupancyBand = SectorOccupancyBand.MediumAvailability;
            StatusLabel = "Disponibilità media";
        }
        else
        {
            OccupancyBand = SectorOccupancyBand.HighAvailability;
            StatusLabel = "Ampia disponibilità";
        }

        OnPropertyChanged(nameof(AvailabilityDisplay));
        OnPropertyChanged(nameof(PriceDisplay));
    }
}
