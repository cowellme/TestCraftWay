using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Dto;
using Shared.Models;
using Shared.Services;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize(Roles = "Viewer, Operator, Supervisor")]
    public class OrderController(IOrderService orderService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetOrders(CancellationToken ct)
        {
            try
            {
                var orders = await orderService.GetAllAsync(ct);
                return Ok(orders);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetOrderById(Guid id, CancellationToken ct)
        {
            try
            {
                var order = await orderService.GetByIdAsync(id, ct);
                if (order == null)
                {
                    return NotFound();
                }
                return Ok(order);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id:guid}/search")]
        public async Task<IActionResult> SearchOrder(Guid id, [FromBody] SearchOrderRequest request, CancellationToken ct)
        {
            try
            {
                var order = await orderService.SearchOrdersAsync(request.CustomerName, request.Status, request.CustomerComment, ct);
                if (order == null)
                {
                    return NotFound();
                }
                return Ok(order);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id:guid}/summary")]
        public async Task<IActionResult> GetOrderSummary(Guid id, CancellationToken ct)
        {
            try
            {
                var order = await orderService.GetByIdAsync(id, ct);
                if (order == null)
                {
                    return NotFound();
                }
                return Ok(order.ToSummary());
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        [Authorize(Roles = "Operator, Supervisor")]
        public async Task<IActionResult> AddOrder([FromBody] Order order, CancellationToken ct)
        {
            
            try
            {
                var createdOrder = await orderService.AddAsync(order, ct);
                return Ok( new { id = createdOrder.Id, order = createdOrder });

            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> UpdateOrder(Guid id, [FromBody] Order order, CancellationToken ct)
        {
            
            try
            {
                if (id != order.Id)
                {
                    return BadRequest("Order ID not found.");
                }
                var updated = await orderService.UpdateAsync(order, ct);
                if (!updated)
                {
                    return NotFound();
                }
                return NoContent(); ;
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Supervisor")]
        public async Task<IActionResult> DeleteOrder(Guid id, CancellationToken ct)
        {
            try
            {
                var deleted = await orderService.DeleteAsync(id, ct);
                if (!deleted)
                {
                    return NotFound();
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPatch("{id:guid}/status")]
        [Authorize(Roles = "Operator, Supervisor")]
        public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeOrderStatusRequest request, CancellationToken ct)
        {
            try
            {
                if (request.TargetStatus is not (OrderStatus.Confirmed or OrderStatus.Shipped or OrderStatus.Cancelled))
                    return BadRequest("Допустимые статусы: Confirmed, Shipped, Cancelled.");


                var role = User.IsInRole("Supervisor") ? EmployeeRole.Supervisor : EmployeeRole.Operator;

                var result = await orderService.ChangeOrderStatusAsync(id, request.TargetStatus, role, ct);

                return result switch
                {
                    ChangeStatusResult.Success => NoContent(),
                    ChangeStatusResult.Forbidden => Forbid(),
                    ChangeStatusResult.NotFound => NotFound(),
                    ChangeStatusResult.InvalidTransition => Conflict("Переход из текущего статуса запрещён."),
                    _ => throw new InvalidOperationException($"Неизвестный результат: {result}")
                };
            }
            catch(Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
