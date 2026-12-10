using Shared.Data;
using Shared.Dto;
using Shared.Models;
using Shared.Services;
using Xunit;

namespace Shared.Tests;

public class OrderServiceTests
{
    private readonly InMemoryRepository<Order, Guid> _repository = new();
    private readonly OrderService _service;

    public OrderServiceTests() => _service = new OrderService(_repository);

    [Fact]
    public async Task SearchReturnsOnlyTheOrderMatchingAllThreeFilters()
    {
        var ct = TestContext.Current.CancellationToken;
        var match = new Order("Ромашка", 100m, "Нужна доставка утром");
        var otherCustomer = new Order("Маяк", 100m, "Нужна доставка утром");
        var otherComment = new Order("Ромашка", 100m, "Самовывоз");
        var otherStatus = new Order("Ромашка", 100m, "Нужна доставка утром");
        match.ConfirmOrder();
        otherCustomer.ConfirmOrder();
        otherComment.ConfirmOrder();
        await _repository.AddRangeAsync([match, otherCustomer, otherComment, otherStatus], ct);

        var result = await _service.SearchOrdersAsync("РОМАШКА", OrderStatus.Confirmed, "ДОСТАВКА", ct);

        Assert.Equal(match.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task ShippingRequiresConfirmationAndMakesTheOrderFinal()
    {
        var ct = TestContext.Current.CancellationToken;
        var order = await _repository.AddAsync(new Order("Маяк"), ct);

        Assert.Equal(ChangeStatusResult.InvalidTransition, await _service.ChangeOrderStatusAsync(
            order.Id, OrderStatus.Shipped, EmployeeRole.Operator, ct));
        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Equal(ChangeStatusResult.Success, await _service.ChangeOrderStatusAsync(
            order.Id, OrderStatus.Confirmed, EmployeeRole.Operator, ct));
        Assert.Equal(ChangeStatusResult.Success, await _service.ChangeOrderStatusAsync(
            order.Id, OrderStatus.Shipped, EmployeeRole.Operator, ct));
        Assert.Equal(ChangeStatusResult.InvalidTransition, await _service.ChangeOrderStatusAsync(
            order.Id, OrderStatus.Cancelled, EmployeeRole.Supervisor, ct));
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public async Task ViewerCannotConfirmAndOnlySupervisorCanCancel()
    {
        var ct = TestContext.Current.CancellationToken;
        var order = await _repository.AddAsync(new Order("Орбита"), ct);

        Assert.Equal(ChangeStatusResult.Forbidden, await _service.ChangeOrderStatusAsync(
            order.Id, OrderStatus.Confirmed, EmployeeRole.Viewer, ct));
        Assert.Equal(ChangeStatusResult.Forbidden, await _service.ChangeOrderStatusAsync(
            order.Id, OrderStatus.Cancelled, EmployeeRole.Operator, ct));
        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Equal(ChangeStatusResult.Success, await _service.ChangeOrderStatusAsync(
            order.Id, OrderStatus.Cancelled, EmployeeRole.Supervisor, ct));
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public async Task ConcurrentShipAndCancelAllowExactlyOneTransition()
    {
        var ct = TestContext.Current.CancellationToken;
        var order = await _repository.AddAsync(new Order("Вектор"), ct);
        order.ConfirmOrder();
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<ChangeStatusResult> ChangeWhenReleased(OrderStatus target, EmployeeRole role)
        {
            await start.Task.WaitAsync(ct).ConfigureAwait(false);
            return await _service.ChangeOrderStatusAsync(order.Id, target, role, ct);
        }

        var ship = ChangeWhenReleased(OrderStatus.Shipped, EmployeeRole.Operator);
        var cancel = ChangeWhenReleased(OrderStatus.Cancelled, EmployeeRole.Supervisor);
        start.SetResult();
        await Task.WhenAll(ship, cancel);

        var finalStatus = order.Status;
        Assert.Contains(finalStatus, new[] { OrderStatus.Shipped, OrderStatus.Cancelled });
        Assert.Equal(finalStatus == OrderStatus.Shipped
            ? ChangeStatusResult.Success : ChangeStatusResult.InvalidTransition, await ship);
        Assert.Equal(finalStatus == OrderStatus.Cancelled
            ? ChangeStatusResult.Success : ChangeStatusResult.InvalidTransition, await cancel);
    }

    [Fact]
    public async Task CancelledRequestLeavesTheOrderUnchanged()
    {
        var ct = TestContext.Current.CancellationToken;
        var order = await _repository.AddAsync(new Order("Альфа"), ct);
        var cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _service.ChangeOrderStatusAsync(order.Id, OrderStatus.Confirmed, EmployeeRole.Operator, cancelled));

        Assert.Equal(OrderStatus.New, order.Status);
    }
}
