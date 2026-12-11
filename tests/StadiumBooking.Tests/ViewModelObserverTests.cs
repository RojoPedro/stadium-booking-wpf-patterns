using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Decorator;
using StadiumBooking.Core.Patterns.Factory;
using StadiumBooking.Core.Services;
using StadiumBooking.Wpf.ViewModels;

namespace StadiumBooking.Tests;

public class ViewModelObserverTests
{
    [Fact]
    public void StatsAndActivityLog_UpdateOnBookingConfirmed_AndStopUpdatingAfterDispose()
    {
        var manager = new BookingManager(new EventCreatorFactory());
        var stats = new StatsViewModel(manager);
        var log = new ActivityLogViewModel(manager);

        int initialLogCount = log.Entries.Count;
        Assert.True(manager.AddToCart(SectorId.CurvaNord, new BaseTicketOrder("Curva Nord", 25m, 2)).Success);
        Assert.True(manager.Checkout().Success);

        Assert.Equal(50m, stats.TotalRevenue);
        Assert.True(log.Entries.Count > initialLogCount);

        // Disiscrizione esplicita tramite Dispose (-=) per evitare memory leak
        stats.Dispose();
        log.Dispose();
        int logCountAfterDispose = log.Entries.Count;

        Assert.True(manager.AddToCart(SectorId.CurvaNord, new BaseTicketOrder("Curva Nord", 25m, 2)).Success);
        Assert.True(manager.Checkout().Success);

        Assert.Equal(50m, stats.TotalRevenue);
        Assert.Equal(logCountAfterDispose, log.Entries.Count);
    }

    [Fact]
    public void BookingPanelViewModel_ComposesDecoratorsLive_FromCheckboxes()
    {
        var manager = new BookingManager(new EventCreatorFactory());
        var panel = new BookingPanelViewModel(manager);
        var sectorVm = new SectorViewModel(manager.ActiveEvent.GetSector(SectorId.TribunaOvest), 60m);

        panel.SelectedSector = sectorVm;
        panel.Quantity = 2;
        panel.IncludeInsurance = true;
        panel.IncludeFastTrack = true;

        Assert.Equal(80m, panel.PreviewUnitPrice);
        Assert.Equal(160m, panel.PreviewTotalPrice);
        Assert.Contains("Assicurazione", panel.PreviewDescription);
        Assert.Contains("Fast Track", panel.PreviewDescription);
    }
}
