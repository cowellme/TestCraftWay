using Shared.Models;

namespace WebApi.Controllers
{
    public class SearchOrderRequest
    {
        public OrderStatus? Status { get; internal set; }
        public string? CustomerName { get; internal set; }
        public string? CustomerComment { get; internal set; }
    }
}