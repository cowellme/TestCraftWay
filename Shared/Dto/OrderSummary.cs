using Shared.Models;

namespace Shared.Dto
{
    public class OrderSummary
    {
        public Guid Id { get; internal set; }
        public string CustomerName { get; internal set; } = string.Empty;
        public OrderStatus Status { get; internal set; }
        public string CustomerComment { get; internal set; } = string.Empty;
    }
}