using StadiumBooking.Core.Patterns.Decorator;

namespace StadiumBooking.Tests;

public class TicketDecoratorTests
{
    [Fact]
    public void BaseTicketOrder_ComputesTotalAndDescription()
    {
        ITicketOrder order = new BaseTicketOrder("Tribuna Ovest", 60m, 2);

        Assert.Equal(2, order.Quantity);
        Assert.Equal(60m, order.GetUnitPrice());
        Assert.Equal(120m, order.GetTotalPrice());
        Assert.Equal("Tribuna Ovest x2", order.GetDescription());
    }

    [Fact]
    public void StackedDecorators_AddPerTicketExtras_AndComposeDescription()
    {
        ITicketOrder order = new BaseTicketOrder("Tribuna Ovest", 60m, 3);
        order = new CancellationInsuranceDecorator(order); // +12
        order = new FastTrackDecorator(order);             // +8
        order = new VipLoungeDecorator(order);             // +35

        Assert.Equal(115m, order.GetUnitPrice());
        Assert.Equal(345m, order.GetTotalPrice());
        Assert.Equal("Tribuna Ovest x3 + Assicurazione annullamento + Fast Track + Lounge VIP", order.GetDescription());
    }

    [Fact]
    public void BaseTicketOrder_RejectsInvalidQuantityOrNegativePrice()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BaseTicketOrder("Curva Nord", 25m, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BaseTicketOrder("Curva Nord", -1m, 1));
    }
}
