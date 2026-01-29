using System;

namespace Shop.Domain.Entities
{
    public class Product
    {
        public Guid Id { get; private set; }
        public string Name { get; private set; }
        public string Slug { get; private set; }
        public decimal Price { get; private set; }
        public string Currency { get; private set; } = "EUR";
        public int Stock { get; private set; }
        public bool IsActive { get; private set; }
        public string? ImageUrl { get; private set; }

        public Product(string name, string slug, decimal price, int stock)
        {
            Id = Guid.NewGuid();
            Name = name;
            Slug = slug;
            Price = price;
            Stock = stock;
            IsActive = true;
        }

        // Domain Logic
        public void UpdatePrice(decimal newPrice)
        {
            if (newPrice < 0) throw new ArgumentException("Price cannot be negative");
            Price = newPrice;
        }

        public void DecrementStock(int quantity)
        {
            if (Stock < quantity) throw new InvalidOperationException("Insufficient stock");
            Stock -= quantity;
        }

        public void UpdateImageUrl(string imageUrl)
        {
            ImageUrl = imageUrl;
        }
    }
}
