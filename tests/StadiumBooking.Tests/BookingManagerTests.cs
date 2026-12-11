using StadiumBooking.Core.Domain;
using StadiumBooking.Core.Patterns.Decorator;
using StadiumBooking.Core.Patterns.Factory;
using StadiumBooking.Core.Services;

namespace StadiumBooking.Tests;

public class BookingManagerTests
{
    [Fact]
    public void InitializesThreeEvents_WithChampionshipAsDefault()
    {
        var manager = new BookingManager(new EventCreatorFactory());

        Assert.Equal(3, manager.Events.Count);
        Assert.Equal(EventType.ChampionshipMatch, manager.ActiveEvent.Type);
    }

    [Fact]
    public void AddToCart_RejectsClosedSector_AndAggregateOverbookingAcrossLines()
    {
        var manager = new BookingManager(new EventCreatorFactory());
        manager.SelectEvent(EventType.DerbyFinal);

        // Parterre chiuso nel Derby
        var closedResult = manager.AddToCart(SectorId.Parterre, new BaseTicketOrder("Parterre", 0m, 1));
        Assert.False(closedResult.Success);

        // Tribuna VIP ha 5 posti liberi (35/40 già venduti in prevendita)
        var vip = manager.ActiveEvent.GetSector(SectorId.TribunaVip);
        Assert.Equal(5, vip.AvailableSeats);

        var firstAdd = manager.AddToCart(SectorId.TribunaVip, new BaseTicketOrder(vip.Name, 216m, 3));
        Assert.True(firstAdd.Success);

        // Somma righe nel carrello (3 + 3 = 6 > 5) deve essere bloccata!
        var secondAdd = manager.AddToCart(SectorId.TribunaVip, new BaseTicketOrder(vip.Name, 216m, 3));
        Assert.False(secondAdd.Success);
    }

    [Fact]
    public void Checkout_DecrementsSeats_ClearsCart_AndNotifiesObservers()
    {
        var manager = new BookingManager(new EventCreatorFactory());
        Booking? received = null;
        int cartChangedCount = 0;

        manager.BookingConfirmed += b => received = b;
        manager.CartChanged += () => cartChangedCount++;

        int before = manager.ActiveEvent.GetSector(SectorId.CurvaNord).AvailableSeats;
        ITicketOrder order = new FastTrackDecorator(new BaseTicketOrder("Curva Nord", 25m, 2)); // 33 * 2 = 66
        Assert.True(manager.AddToCart(SectorId.CurvaNord, order).Success);

        var result = manager.Checkout();

        Assert.True(result.Success);
        Assert.NotNull(received);
        Assert.Equal(66m, received!.TotalAmount);
        Assert.Equal(2, received.TotalTickets);
        Assert.Empty(manager.CartItems);
        Assert.Equal(before - 2, manager.ActiveEvent.GetSector(SectorId.CurvaNord).AvailableSeats);
        Assert.Equal(66m, manager.GetTotalRevenueForActiveEvent());
        Assert.True(cartChangedCount >= 2);
    }

    [Fact]
    public void Checkout_EmptyCart_ReturnsFailure_WithoutFiringEvent()
    {
        var manager = new BookingManager(new EventCreatorFactory());
        bool fired = false;
        manager.BookingConfirmed += _ => fired = true;

        var result = manager.Checkout();

        Assert.False(result.Success);
        Assert.False(fired);
    }

    [Fact]
    public void SelectEvent_ClearsCart_AndRaisesActiveEventChangedAndCartChanged()
    {
        var manager = new BookingManager(new EventCreatorFactory());
        Assert.True(manager.AddToCart(SectorId.CurvaNord, new BaseTicketOrder("Curva Nord", 25m, 1)).Success);

        StadiumEvent? newActive = null;
        bool cartClearedEvent = false;
        manager.ActiveEventChanged += e => newActive = e;
        manager.CartChanged += () => cartClearedEvent = true;

        manager.SelectEvent(EventType.LiveConcert);

        Assert.NotNull(newActive);
        Assert.Equal(EventType.LiveConcert, newActive!.Type);
        Assert.Empty(manager.CartItems);
        Assert.True(cartClearedEvent);
    }

    [Fact]
    public void ObserverUnsubscription_StopsReceivingBookingConfirmed()
    {
        var manager = new BookingManager(new EventCreatorFactory());
        int notifications = 0;
        Action<Booking> handler = _ => notifications++;

        manager.BookingConfirmed += handler;
        Assert.True(manager.AddToCart(SectorId.CurvaNord, new BaseTicketOrder("Curva Nord", 25m, 1)).Success);
        Assert.True(manager.Checkout().Success);
        Assert.Equal(1, notifications);

        manager.BookingConfirmed -= handler;
        Assert.True(manager.AddToCart(SectorId.CurvaNord, new BaseTicketOrder("Curva Nord", 25m, 1)).Success);
        Assert.True(manager.Checkout().Success);
        Assert.Equal(1, notifications);
    }
}
