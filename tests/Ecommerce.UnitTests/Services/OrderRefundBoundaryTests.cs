using Ecommerce.Domain.Entities;
using Ecommerce.Domain.Enums;
using FluentAssertions;
using MockQueryable.Moq;
using Moq;

namespace Ecommerce.UnitTests.Services;

public partial class OrderServiceTests
{
    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    public async Task RecordRefund_AfterEarlierPartialRefund_DoesNotRegressDeliveryOrRestoreDispatchedStock(OrderStatus current)
    {
        var product = new Product { Id = Guid.NewGuid(), Quantity = 3, TotalSold = 2 };
        var variant = new ProductVariant { Id = Guid.NewGuid(), Quantity = 3 };
        var order = new Order {
            OrderId = Guid.NewGuid(), PaymentIntentId = "refund-status-test", TotalPrice = 100, IsPaid = true,
            PaymentMethod = "card", OrderStatus = OrderStatus.RefundInitiated,
            StatusBeforeRefund = OrderStatus.Processing,
            OrderItems = [new OrderItem { Quantity = 2, Product = product, ProductVariant = variant }]
        };
        _orderRepoMock.Setup(r => r.Query()).Returns(new[] { order }.AsQueryable().BuildMock());
        await _sut.RecordRefundAsync(order.PaymentIntentId, 10);
        order.OrderStatus = current; // Fulfillment progresses after the first partial refund.
        order.StatusBeforeRefund = OrderStatus.Processing; // Persisted by versions preceding this fix.
        await _sut.RecordRefundAsync(order.PaymentIntentId, 100);
        order.OrderStatus.Should().Be(OrderStatus.Refunded);
        product.Quantity.Should().Be(3, "a delivered or dispatched item is not returned to inventory by a refund alone");
        variant.Quantity.Should().Be(3);
        order.StockRestored.Should().BeFalse();
        order.StatusBeforeRefund.Should().BeNull();
    }

    [Fact]
    public async Task RecordPartialRefund_PreservesCurrentDeliveryStateAndClearsObsoleteState()
    {
        var order = new Order { OrderId = Guid.NewGuid(), PaymentIntentId = "partial-status-test", TotalPrice = 100, IsPaid = true, PaymentMethod = "card", OrderStatus = OrderStatus.RefundInitiated, StatusBeforeRefund = OrderStatus.Processing };
        _orderRepoMock.Setup(r => r.Query()).Returns(new[] { order }.AsQueryable().BuildMock());
        await _sut.RecordRefundAsync(order.PaymentIntentId, 10);
        order.OrderStatus = OrderStatus.Delivered;
        await _sut.RecordRefundAsync(order.PaymentIntentId, 25);
        order.OrderStatus.Should().Be(OrderStatus.Delivered);
        order.RefundedAmount.Should().Be(25);
        order.StatusBeforeRefund.Should().BeNull();
    }

    [Fact]
    public async Task RecordFullRefund_BeforeDispatch_RestoresStockOnlyOnce()
    {
        var product = new Product { Id = Guid.NewGuid(), Quantity = 3, TotalSold = 2 };
        var variant = new ProductVariant { Id = Guid.NewGuid(), Quantity = 3 };
        var order = new Order {
            OrderId = Guid.NewGuid(), PaymentIntentId = "full-refund-test", TotalPrice = 100, IsPaid = true,
            PaymentMethod = "card", OrderStatus = OrderStatus.RefundInitiated, StatusBeforeRefund = OrderStatus.Processing,
            OrderItems = [new OrderItem { Quantity = 2, Product = product, ProductVariant = variant }]
        };
        _orderRepoMock.Setup(r => r.Query()).Returns(new[] { order }.AsQueryable().BuildMock());
        await _sut.RecordRefundAsync(order.PaymentIntentId, 100);
        await _sut.RecordRefundAsync(order.PaymentIntentId, 100);
        order.OrderStatus.Should().Be(OrderStatus.Refunded);
        product.Quantity.Should().Be(5);
        product.TotalSold.Should().Be(0);
        variant.Quantity.Should().Be(5);
        order.StockRestored.Should().BeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(100.01)]
    [InlineData(1.001)]
    public async Task RefundOrder_InvalidAmount_DoesNotCallGatewayOrChangeOrder(decimal amount)
    {
        var order = new Order { OrderId = Guid.NewGuid(), TotalPrice = 100, IsPaid = true, PaymentMethod = "card", OrderStatus = OrderStatus.Processing };
        _orderRepoMock.Setup(r => r.Query()).Returns(new[] { order }.AsQueryable().BuildMock());
        await FluentActions.Invoking(() => _sut.RefundOrderAsync(order.OrderId, amount, "Isolated test")).Should().ThrowAsync<ArgumentException>();
        order.OrderStatus.Should().Be(OrderStatus.Processing);
        order.RefundedAmount.Should().Be(0);
        _paymentGatewayMock.Verify(g => g.RefundAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RefundOrder_RetryAndIncreasingTotal_OnlyRefundsTheDifference()
    {
        var order = new Order { OrderId = Guid.NewGuid(), PaymentIntentId = "refund-idempotency-test", TotalPrice = 100, IsPaid = true, PaymentMethod = "card", OrderStatus = OrderStatus.Processing };
        _orderRepoMock.Setup(r => r.Query()).Returns(new[] { order }.AsQueryable().BuildMock());
        _paymentGatewayMock.Setup(g => g.RefundAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>())).ReturnsAsync("isolated-refund");
        await _sut.RefundOrderAsync(order.OrderId, 25, "First partial refund");
        await _sut.RefundOrderAsync(order.OrderId, 25, "Retry");
        await _sut.RefundOrderAsync(order.OrderId, 60, "Second partial refund");
        order.RefundedAmount.Should().Be(60);
        _paymentGatewayMock.Verify(g => g.RefundAsync(order.PaymentIntentId, 25, It.IsAny<string>()), Times.Once);
        _paymentGatewayMock.Verify(g => g.RefundAsync(order.PaymentIntentId, 35, It.IsAny<string>()), Times.Once);
        _paymentGatewayMock.Verify(g => g.RefundAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()), Times.Exactly(2));
    }
}
