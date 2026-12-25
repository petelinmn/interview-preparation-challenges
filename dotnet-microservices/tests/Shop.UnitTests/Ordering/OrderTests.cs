using Shop.Contracts.Messages;
using Shop.Ordering.Domain;

namespace Shop.UnitTests.Ordering;

public class OrderTests
{
    private static readonly DateTimeOffset T0 = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
    private static readonly DateTimeOffset T1 = T0.AddMinutes(5);

    private static Order NewOrder() => Order.Create(Guid.NewGuid(),
        [
            new OrderItem { ProductId = Guid.NewGuid(), ProductName = "a", Quantity = 2, UnitPriceCents = 1000 },
            new OrderItem { ProductId = Guid.NewGuid(), ProductName = "b", Quantity = 1, UnitPriceCents = 550 },
        ], T0);

    private static Order In(OrderStatus status)
    {
        var o = NewOrder();
        o.Status = status;
        return o;
    }

    // ---- создание ----

    [Fact]
    public void Create_StartsPending_WithTotalAndVersion()
    {
        var o = NewOrder();
        Assert.Equal(OrderStatus.Pending, o.Status);
        Assert.Equal(2550, o.TotalCents);
        Assert.Equal(1, o.Version);
        Assert.All(o.Items, i => Assert.Equal(o.Id, i.OrderId));
        Assert.Equal(T0, o.UpdatedAt);
    }

    [Fact]
    public void Create_RejectsEmptyOrder() => Assert.Throws<ArgumentException>(() => Order.Create(Guid.NewGuid(), [], T0));

    [Fact]
    public void Create_RejectsDuplicateProducts()
    {
        var id = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => Order.Create(Guid.NewGuid(),
            [new OrderItem { ProductId = id, Quantity = 1 }, new OrderItem { ProductId = id, Quantity = 1 }], T0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_RejectsNonPositiveQuantity(int q) =>
        Assert.Throws<ArgumentException>(() => Order.Create(Guid.NewGuid(), [new OrderItem { ProductId = Guid.NewGuid(), Quantity = q }], T0));

    [Fact]
    public void Create_TotalOverflow_Throws() =>
        Assert.Throws<OverflowException>(() => Order.Create(Guid.NewGuid(),
            [new OrderItem { ProductId = Guid.NewGuid(), Quantity = 100, UnitPriceCents = long.MaxValue / 10 }], T0));

    [Fact]
    public void Lines_MirrorItems()
    {
        var o = NewOrder();
        Assert.Equal(o.Items.Select(i => (i.ProductId, i.Quantity, i.UnitPriceCents)),
            o.Lines.Select(l => (l.ProductId, l.Quantity, l.UnitPriceCents)));
    }

    // ---- StockReserved ----

    [Fact]
    public void StockReserved_FromPending_RequestsPayment()
    {
        var o = NewOrder();
        var msgs = o.OnStockReserved(T1);

        Assert.Equal(OrderStatus.StockReserved, o.Status);
        Assert.Equal(2, o.Version);
        Assert.Equal(T1, o.UpdatedAt);
        var charge = Assert.IsType<ChargePayment>(Assert.Single(msgs));
        Assert.Equal(o.Id, charge.OrderId);
        Assert.Equal(2550, charge.AmountCents);
    }

    [Theory]
    [InlineData(OrderStatus.StockReserved)]
    [InlineData(OrderStatus.Confirmed)]
    public void StockReserved_Duplicate_IsIgnored(OrderStatus status)
    {
        var o = In(status);
        Assert.Empty(o.OnStockReserved(T1));
        Assert.Equal(status, o.Status);
        Assert.Equal(1, o.Version);
    }

    [Theory]
    [InlineData(OrderStatus.Failed)]
    [InlineData(OrderStatus.Cancelled)]
    public void StockReserved_AfterOrderClosed_ReleasesLateReservation(OrderStatus status)
    {
        var o = In(status);
        Assert.IsType<ReleaseStock>(Assert.Single(o.OnStockReserved(T1)));
        Assert.Equal(status, o.Status);
        Assert.Equal(1, o.Version);   // статус не менялся
    }

    // ---- StockRejected ----

    [Fact]
    public void StockRejected_FromPending_FailsOrder()
    {
        var o = NewOrder();
        var msgs = o.OnStockRejected("нет товара", T1);

        Assert.Equal(OrderStatus.Failed, o.Status);
        Assert.Equal("нет товара", o.FailureReason);
        var failed = Assert.IsType<OrderFailed>(Assert.Single(msgs));
        Assert.Equal("нет товара", failed.Reason);
        Assert.Equal(o.UserId, failed.UserId);
    }

    [Theory]
    [InlineData(OrderStatus.StockReserved)]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Failed)]
    [InlineData(OrderStatus.Cancelled)]
    public void StockRejected_InOtherStates_IsIgnored(OrderStatus status)
    {
        var o = In(status);
        Assert.Empty(o.OnStockRejected("x", T1));
        Assert.Equal(status, o.Status);
    }

    // ---- PaymentSucceeded ----

    [Fact]
    public void PaymentSucceeded_FromStockReserved_ConfirmsOrder()
    {
        var o = In(OrderStatus.StockReserved);
        var msgs = o.OnPaymentSucceeded(T1);

        Assert.Equal(OrderStatus.Confirmed, o.Status);
        var confirmed = Assert.IsType<OrderConfirmed>(Assert.Single(msgs));
        Assert.Equal(2550, confirmed.TotalCents);
    }

    [Theory]
    [InlineData(OrderStatus.Failed)]
    [InlineData(OrderStatus.Cancelled)]
    public void PaymentSucceeded_AfterOrderClosed_RequestsRefund(OrderStatus status)
    {
        var o = In(status);
        Assert.IsType<RefundPayment>(Assert.Single(o.OnPaymentSucceeded(T1)));
        Assert.Equal(status, o.Status);
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed)]
    public void PaymentSucceeded_OtherStates_IsIgnored(OrderStatus status)
    {
        var o = In(status);
        Assert.Empty(o.OnPaymentSucceeded(T1));
        Assert.Equal(status, o.Status);
    }

    // ---- PaymentFailed ----

    [Fact]
    public void PaymentFailed_FromStockReserved_FailsAndCompensates()
    {
        var o = In(OrderStatus.StockReserved);
        var msgs = o.OnPaymentFailed("отклонён", T1);

        Assert.Equal(OrderStatus.Failed, o.Status);
        Assert.Equal("отклонён", o.FailureReason);
        Assert.Collection(msgs, m => Assert.IsType<ReleaseStock>(m), m => Assert.IsType<OrderFailed>(m));
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Failed)]
    [InlineData(OrderStatus.Cancelled)]
    public void PaymentFailed_OtherStates_IsIgnored(OrderStatus status)
    {
        var o = In(status);
        Assert.Empty(o.OnPaymentFailed("x", T1));
        Assert.Equal(status, o.Status);
    }

    // ---- отмена ----

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.StockReserved)]
    public void Cancel_WhenOpen_ReleasesStock(OrderStatus status)
    {
        var o = In(status);
        var msgs = o.Cancel(T1);

        Assert.NotNull(msgs);
        Assert.Equal(OrderStatus.Cancelled, o.Status);
        Assert.Collection(msgs!, m => Assert.IsType<ReleaseStock>(m), m => Assert.IsType<OrderFailed>(m));
    }

    [Theory]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Failed)]
    [InlineData(OrderStatus.Cancelled)]
    public void Cancel_WhenClosed_IsRefused(OrderStatus status)
    {
        var o = In(status);
        Assert.Null(o.Cancel(T1));
        Assert.Equal(status, o.Status);
        Assert.Equal(1, o.Version);
    }

    // ---- таймаут ----

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.StockReserved)]
    public void Timeout_WhenOpen_FailsAndCompensates(OrderStatus status)
    {
        var o = In(status);
        var msgs = o.Timeout(T1);

        Assert.Equal(OrderStatus.Failed, o.Status);
        Assert.Contains("время", o.FailureReason);
        Assert.Collection(msgs, m => Assert.IsType<ReleaseStock>(m), m => Assert.IsType<OrderFailed>(m));
    }

    [Theory]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Failed)]
    [InlineData(OrderStatus.Cancelled)]
    public void Timeout_WhenClosed_DoesNothing(OrderStatus status)
    {
        var o = In(status);
        Assert.Empty(o.Timeout(T1));
        Assert.Equal(status, o.Status);
    }

    // ---- общие свойства автомата ----

    [Fact]
    public void ClosedOrders_NeverChangeStatus_WhateverEventsArrive()
    {
        foreach (var closed in new[] { OrderStatus.Confirmed, OrderStatus.Failed, OrderStatus.Cancelled })
        {
            var o = In(closed);
            o.OnStockReserved(T1);
            o.OnStockRejected("x", T1);
            o.OnPaymentSucceeded(T1);
            o.OnPaymentFailed("x", T1);
            o.Cancel(T1);
            o.Timeout(T1);
            Assert.Equal(closed, o.Status);
            Assert.Equal(1, o.Version);
            Assert.True(o.IsTerminal);
        }
    }

    [Fact]
    public void Version_GrowsOnlyOnStatusChange()
    {
        var o = NewOrder();
        o.OnStockReserved(T1);   // v2
        o.OnStockReserved(T1);   // повтор
        o.OnPaymentSucceeded(T1);   // v3
        o.OnPaymentSucceeded(T1);   // повтор
        Assert.Equal(3, o.Version);
    }

    [Fact]
    public void RandomEventSequences_NeverBreakInvariants()
    {
        var rnd = new Random(42);
        for (var run = 0; run < 500; run++)
        {
            var o = NewOrder();
            var wasTerminal = false;
            for (var step = 0; step < 12; step++)
            {
                var before = o.Status;
                var version = o.Version;
                switch (rnd.Next(6))
                {
                    case 0: o.OnStockReserved(T1); break;
                    case 1: o.OnStockRejected("r", T1); break;
                    case 2: o.OnPaymentSucceeded(T1); break;
                    case 3: o.OnPaymentFailed("r", T1); break;
                    case 4: o.Cancel(T1); break;
                    default: o.Timeout(T1); break;
                }

                if (wasTerminal)
                    Assert.Equal(before, o.Status);                 // из конечного состояния не выходят
                Assert.Equal(o.Status != before, o.Version != version);   // версия растёт ровно при смене статуса
                wasTerminal = o.IsTerminal;
            }
        }
    }

    [Fact]
    public void ToStatusEvent_ReflectsOrder()
    {
        var o = NewOrder();
        o.OnStockReserved(T1);
        var e = o.ToStatusEvent();

        Assert.Equal(o.Id, e.OrderId);
        Assert.Equal("StockReserved", e.Status);
        Assert.Equal(2, e.Version);
        Assert.Equal(2550, e.TotalCents);
        Assert.Equal(2, e.Items.Count);
    }
}
