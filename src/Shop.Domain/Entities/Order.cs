using System;
using System.Collections.Generic;
using System.Linq;

namespace Shop.Domain.Entities
{
    public enum OrderStatus
    {
        PendingPayment,
        Paid,
        Shipped,
        Cancelled
    }

    public class Order
    {
        public Guid Id { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public OrderStatus Status { get; private set; }
        public decimal TotalAmount { get; private set; }
        public string Currency { get; private set; } = "EUR";
        
        // Customer Snapshot (Value Objects ideally, simpler properties for now)
        public string CustomerEmail { get; private set; }
        public string? ShippingAddress { get; private set; }
        public Guid? CustomerId { get; private set; } // Nullable for Guest

        private readonly List<OrderItem> _items = new();
        public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

        public Order(string customerEmail, string? shippingAddress, Guid? customerId = null)
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            Status = OrderStatus.PendingPayment;
            CustomerEmail = customerEmail;
            ShippingAddress = shippingAddress;
            CustomerId = customerId;
        }

        public void AddItem(Product product, int quantity)
        {
            var item = new OrderItem(Id, product.Id, product.Name, quantity, product.Price);
            _items.Add(item);
            RecalculateTotal();
        }

        public void MarkAsPaid()
        {
            if (Status == OrderStatus.PendingPayment)
            {
                Status = OrderStatus.Paid;
            }
        }

        private void RecalculateTotal()
        {
            TotalAmount = _items.Sum(i => i.TotalPrice);
        }
    }

    public class OrderItem
    {
        public Guid Id { get; private set; }
        public Guid OrderId { get; private set; }
        public Guid ProductId { get; private set; }
        public string ProductName { get; private set; }
        public int Quantity { get; private set; }
        public decimal UnitPrice { get; private set; }
        public decimal TotalPrice => Quantity * UnitPrice;

        public OrderItem(Guid orderId, Guid productId, string productName, int quantity, decimal unitPrice)
        {
            Id = Guid.NewGuid();
            OrderId = orderId;
            ProductId = productId;
            ProductName = productName;
            Quantity = quantity;
            UnitPrice = unitPrice;
        }
    }
}
