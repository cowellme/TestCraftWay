using Shared.Data;
using Shared.Dto;
using Shared.Models;

namespace Shared.Services
{
    public interface IOrderService
    {
        Task<IReadOnlyList<OrderSummary>> SearchOrdersAsync(
            string? customerName = null,
            OrderStatus? status = null,
            string? commentContains = null,
            CancellationToken ct = default);

        Task<ChangeStatusResult> ChangeOrderStatusAsync(
            Guid orderId,
            OrderStatus targetStatus,
            EmployeeRole role,
            CancellationToken ct = default);
        Task<List<Order>> GetAllAsync(CancellationToken ct);
        Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
        Task<Order> AddAsync(Order order, CancellationToken ct);
        Task<bool> UpdateAsync(Order order, CancellationToken ct);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct);
        Task AddRangeAsync(IEnumerable<Order> orders, CancellationToken ct);
    }

    public class OrderService(IRepository<Order, Guid> repository) : IOrderService
    {
        public async Task<List<Order>> GetAllAsync(CancellationToken ct) => await repository.GetAllAsync(ct);
        public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct) => await repository.GetByIdAsync(id, ct);
        public async Task<Order> AddAsync(Order order, CancellationToken ct) => await repository.AddAsync(order, ct);
        public async Task<bool> UpdateAsync(Order order, CancellationToken ct) => await repository.UpdateAsync(order, ct);
        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct) => await repository.DeleteAsync(id, ct);
        public async Task AddRangeAsync(IEnumerable<Order> orders, CancellationToken ct) => await repository.AddRangeAsync(orders, ct);

        public async Task<IReadOnlyList<OrderSummary>> SearchOrdersAsync(
            string? customerName = null,
            OrderStatus? status = null,
            string? commentContains = null,
            CancellationToken ct = default)
        {
            IEnumerable<Order> orders = await repository.GetAllAsync(ct);

            if (!string.IsNullOrWhiteSpace(customerName))
                orders = orders.Where(o =>
                    o.CustomerName?.Contains(customerName, StringComparison.OrdinalIgnoreCase) == true);

            if (status.HasValue)
                orders = orders.Where(o => o.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(commentContains))
                orders = orders.Where(o =>
                    o.CustomerComment?.Contains(commentContains, StringComparison.OrdinalIgnoreCase) == true);

            return [.. orders.Select(o => o.ToSummary())];
        }

        public async Task<ChangeStatusResult> ChangeOrderStatusAsync(
            Guid orderId,
            OrderStatus targetStatus,
            EmployeeRole role, 
            CancellationToken ct = default)

        {
            ct.ThrowIfCancellationRequested();

            if (!OrderPermissions.CanChangeStatus(role, targetStatus))
                return ChangeStatusResult.Forbidden;

            var order = await repository.GetByIdAsync(orderId, ct);
            if (order is null)
                return ChangeStatusResult.NotFound;

            ct.ThrowIfCancellationRequested();

            try
            {
                switch (targetStatus)
                {
                    case OrderStatus.Confirmed:
                        order.ConfirmOrder();
                        break;

                    case OrderStatus.Shipped:
                        order.ShipOrder();
                        break;

                    case OrderStatus.Cancelled:
                        order.CancelOrder();
                        break;

                    default:
                        return ChangeStatusResult.InvalidTransition;
                }
            }
            catch (InvalidOperationException)
            {
                return ChangeStatusResult.InvalidTransition;
            }

            return ChangeStatusResult.Success;
        }

    }
}
