using System.Windows;
using StadiumBooking.Core.Patterns.Factory;
using StadiumBooking.Core.Services;
using StadiumBooking.Wpf.ViewModels;
using StadiumBooking.Wpf.Views;

namespace StadiumBooking.Wpf;

/// <summary>
/// COMPOSITION ROOT ESPLICITA:
/// È l'unico punto dell'applicazione dove vengono collegati tutti i pezzi concreti ("new").
/// Nessun container DI nascosto: puoi leggere qui tutto il grafo delle dipendenze in 10 righe!
/// </summary>
public partial class App : Application
{
    private MainViewModel? _mainViewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 1. Core: Factory + Servizio applicativo (Subject degli Observer)
        var eventCreatorFactory = new EventCreatorFactory();
        var bookingManager = new BookingManager(eventCreatorFactory);

        // 2. ViewModels (Observer iscritti a BookingManager)
        var bookingPanelVm = new BookingPanelViewModel(bookingManager);
        var cartVm = new CartViewModel(bookingManager);
        var statsVm = new StatsViewModel(bookingManager);
        var activityLogVm = new ActivityLogViewModel(bookingManager);

        _mainViewModel = new MainViewModel(
            bookingManager,
            bookingPanelVm,
            cartVm,
            statsVm,
            activityLogVm);

        // 3. View principale
        var mainWindow = new MainWindow(_mainViewModel);
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Pulizia esplicita: disiscrive tutti gli Observer (-=) per evitare memory leak
        _mainViewModel?.Dispose();
        base.OnExit(e);
    }
}
