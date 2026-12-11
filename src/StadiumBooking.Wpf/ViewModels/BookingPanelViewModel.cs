using StadiumBooking.Core.Patterns.Decorator;
using StadiumBooking.Core.Services;
using StadiumBooking.Wpf.Infrastructure;

namespace StadiumBooking.Wpf.ViewModels;

/// <summary>
/// Gestisce la configurazione della prenotazione per il settore selezionato
/// e assembla in tempo reale la matrioska di DECORATOR (ITicketOrder) dalle checkbox.
/// </summary>
public class BookingPanelViewModel : ViewModelBase
{
    private readonly BookingManager _bookingManager;
    private SectorViewModel? _selectedSector;
    private int _quantity = 1;
    private bool _includeInsurance;
    private bool _includeFastTrack;
    private bool _includeVipLounge;
    private decimal _previewUnitPrice;
    private decimal _previewTotalPrice;
    private string _previewDescription = "Seleziona un settore sullo stadio 3D";
    private string _feedbackMessage = string.Empty;
    private bool _isFeedbackError;

    public IReadOnlyList<int> AvailableQuantities { get; } = [1, 2, 3, 4, 5, 6, 8, 10];

    public SectorViewModel? SelectedSector
    {
        get => _selectedSector;
        set
        {
            if (SetProperty(ref _selectedSector, value))
            {
                FeedbackMessage = string.Empty;
                RecalculatePreview();
                AddToCartCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(HasSelectedOpenSector));
            }
        }
    }

    public bool HasSelectedOpenSector => SelectedSector is { IsOpen: true, AvailableSeats: > 0 };

    public int Quantity
    {
        get => _quantity;
        set
        {
            int clamped = Math.Clamp(value, 1, 10);
            if (SetProperty(ref _quantity, clamped))
                RecalculatePreview();
        }
    }

    public bool IncludeInsurance
    {
        get => _includeInsurance;
        set
        {
            if (SetProperty(ref _includeInsurance, value))
                RecalculatePreview();
        }
    }

    public bool IncludeFastTrack
    {
        get => _includeFastTrack;
        set
        {
            if (SetProperty(ref _includeFastTrack, value))
                RecalculatePreview();
        }
    }

    public bool IncludeVipLounge
    {
        get => _includeVipLounge;
        set
        {
            if (SetProperty(ref _includeVipLounge, value))
                RecalculatePreview();
        }
    }

    public decimal PreviewUnitPrice { get => _previewUnitPrice; private set => SetProperty(ref _previewUnitPrice, value); }
    public decimal PreviewTotalPrice { get => _previewTotalPrice; private set => SetProperty(ref _previewTotalPrice, value); }
    public string PreviewDescription { get => _previewDescription; private set => SetProperty(ref _previewDescription, value); }
    public string FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }
    public bool IsFeedbackError { get => _isFeedbackError; private set => SetProperty(ref _isFeedbackError, value); }

    public RelayCommand AddToCartCommand { get; }

    public BookingPanelViewModel(BookingManager bookingManager)
    {
        _bookingManager = bookingManager ?? throw new ArgumentNullException(nameof(bookingManager));
        AddToCartCommand = new RelayCommand(_ => ExecuteAddToCart(), _ => HasSelectedOpenSector);
    }

    /// <summary>
    /// Qui entra in gioco il DECORATOR PATTERN:
    /// si parte da BaseTicketOrder e lo si avvolge dinamicamente con gli extra selezionati.
    /// </summary>
    public ITicketOrder? BuildCurrentOrder()
    {
        if (SelectedSector is null || !SelectedSector.IsOpen)
            return null;

        ITicketOrder order = new BaseTicketOrder(SelectedSector.Name, SelectedSector.UnitPrice, Quantity);

        if (IncludeInsurance)
            order = new CancellationInsuranceDecorator(order);
        if (IncludeFastTrack)
            order = new FastTrackDecorator(order);
        if (IncludeVipLounge)
            order = new VipLoungeDecorator(order);

        return order;
    }

    public void RefreshSelectedSector()
    {
        RecalculatePreview();
        AddToCartCommand.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(HasSelectedOpenSector));
    }

    private void RecalculatePreview()
    {
        var order = BuildCurrentOrder();
        if (order is null)
        {
            PreviewUnitPrice = 0m;
            PreviewTotalPrice = 0m;
            PreviewDescription = SelectedSector is null
                ? "Clicca un blocco sullo stadio 3D per iniziare"
                : $"{SelectedSector.Name} non è prenotabile per questo evento";
            return;
        }

        PreviewUnitPrice = order.GetUnitPrice();
        PreviewTotalPrice = order.GetTotalPrice();
        PreviewDescription = order.GetDescription();
    }

    private void ExecuteAddToCart()
    {
        if (SelectedSector is null)
            return;

        var order = BuildCurrentOrder();
        if (order is null)
            return;

        var result = _bookingManager.AddToCart(SelectedSector.SectorId, order);
        if (result.Success)
        {
            IsFeedbackError = false;
            FeedbackMessage = $"Aggiunto al carrello: {order.GetDescription()}";
        }
        else
        {
            IsFeedbackError = true;
            FeedbackMessage = result.ErrorMessage ?? "Errore durante l'aggiunta al carrello.";
        }
    }
}
