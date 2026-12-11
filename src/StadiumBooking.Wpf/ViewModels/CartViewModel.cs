using System.Collections.ObjectModel;
using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Services;
using StadiumBooking.Wpf.Infrastructure;

namespace StadiumBooking.Wpf.ViewModels;

public record CartItemRow(Guid Id, string Description, decimal TotalPrice);

/// <summary>
/// ViewModel del Carrello e Checkout.
/// Si iscrive agli eventi di BookingManager (Observer) e si disiscrive in Dispose().
/// </summary>
public class CartViewModel : ViewModelBase, IDisposable
{
    private readonly BookingManager _bookingManager;
    private decimal _totalAmount;
    private string _statusMessage = string.Empty;
    private bool _isError;
    private bool _disposed;

    public ObservableCollection<CartItemRow> Items { get; } = [];
    public decimal TotalAmount { get => _totalAmount; private set => SetProperty(ref _totalAmount, value); }
    public bool HasItems => Items.Count > 0;
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public bool IsError { get => _isError; private set => SetProperty(ref _isError, value); }

    public RelayCommand RemoveItemCommand { get; }
    public RelayCommand CheckoutCommand { get; }

    public CartViewModel(BookingManager bookingManager)
    {
        _bookingManager = bookingManager ?? throw new ArgumentNullException(nameof(bookingManager));

        RemoveItemCommand = new RelayCommand(param =>
        {
            if (param is Guid id)
                _bookingManager.RemoveFromCart(id);
        });

        CheckoutCommand = new RelayCommand(_ => ExecuteCheckout(), _ => HasItems);

        _bookingManager.CartChanged += OnCartChanged;
        _bookingManager.ActiveEventChanged += OnActiveEventChanged;
        _bookingManager.BookingConfirmed += OnBookingConfirmed;

        SyncFromManager();
    }

    private void OnCartChanged() => SyncFromManager();

    private void OnActiveEventChanged(StadiumEvent ev)
    {
        StatusMessage = string.Empty;
        IsError = false;
        SyncFromManager();
    }

    private void OnBookingConfirmed(Booking booking)
    {
        IsError = false;
        StatusMessage = $"Checkout completato! #{booking.Id.ToString()[..6].ToUpperInvariant()} — {booking.TotalTickets} biglietti, totale {booking.TotalAmount:N2} €";
    }

    private void SyncFromManager()
    {
        Items.Clear();
        foreach (var item in _bookingManager.CartItems)
        {
            Items.Add(new CartItemRow(item.Id, item.Order.GetDescription(), item.Order.GetTotalPrice()));
        }

        TotalAmount = _bookingManager.CartTotal;
        OnPropertyChanged(nameof(HasItems));
        CheckoutCommand.RaiseCanExecuteChanged();
    }

    private void ExecuteCheckout()
    {
        var result = _bookingManager.Checkout();
        if (!result.Success)
        {
            IsError = true;
            StatusMessage = result.ErrorMessage ?? "Errore durante il checkout.";
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _bookingManager.CartChanged -= OnCartChanged;
        _bookingManager.ActiveEventChanged -= OnActiveEventChanged;
        _bookingManager.BookingConfirmed -= OnBookingConfirmed;
        _disposed = true;
    }
}
