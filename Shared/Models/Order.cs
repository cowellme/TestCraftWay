using Shared.Dto;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Text;

namespace Shared.Models
{
    public enum OrderStatus
    {
        New,
        Confirmed,
        Shipped,
        Cancelled,
    }

    public class Order
    {

        public Order(string customerName, decimal? sum = 0, string? customerComments = null)
        {
            if (string.IsNullOrWhiteSpace(customerName))
                throw new ArgumentException("Укажите имя клиента.", nameof(customerName));

            CustomerName = customerName;
            CustomerComment = customerComments ?? string.Empty;
            Sum = sum;
        }

        public Guid Id { get; } = Guid.NewGuid();
        public OrderStatus Status { get; private set; } = OrderStatus.New;
        public string CustomerName { get; }
        public decimal? Sum { get; set; }
        public DateTime CreatedAt = DateTime.Now;
        public DateTime UpdatedAt { get; set; } 
        public string CustomerComment { get; set; } = string.Empty;
        private readonly object _statusLock = new();


        public void CancelOrder()
        {
            lock (_statusLock)
            {
                if (Status != OrderStatus.New && Status != OrderStatus.Confirmed)
                {
                    throw new InvalidOperationException(
                        $"Cannot cancel an order with status {Status}.");
                }

                UpdatedAt = DateTime.Now;
                Status = OrderStatus.Cancelled;
            }
        }

        public void ShipOrder()
        {
            lock (_statusLock)
            {
                if (Status == OrderStatus.Confirmed)
                {

                    UpdatedAt = DateTime.Now;
                    Status = OrderStatus.Shipped;
                }
                else
                {
                    throw new InvalidOperationException($"Cannot ship a order. Order is {Status}");
                }
            }
            
        }

        public void ConfirmOrder()
        {
            lock (_statusLock)
            {
                if (Status == OrderStatus.New)
                {

                    UpdatedAt = DateTime.Now;
                    Status = OrderStatus.Confirmed;
                }
                else
                {
                    throw new InvalidOperationException($"Cannot confirm a order. Order is {Status}");
                }
            }
        }

        public OrderSummary ToSummary()
        {
            return new OrderSummary
            {
                Id = this.Id,
                CustomerName = this.CustomerName,
                Status = this.Status,
                CustomerComment = this.CustomerComment
            };
        }
    }
}
