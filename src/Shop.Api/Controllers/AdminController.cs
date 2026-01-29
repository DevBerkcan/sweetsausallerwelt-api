using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;
using Shop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly ShopDbContext _context;
    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;

    public AdminController(
        ShopDbContext context,
        IProductRepository productRepository,
        IOrderRepository orderRepository)
    {
        _context = context;
        _productRepository = productRepository;
        _orderRepository = orderRepository;
    }

    // ============ Dashboard Stats ============

    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStats>> GetStats()
    {
        var totalProducts = await _context.Products.CountAsync();
        var activeProducts = await _context.Products.CountAsync(p => p.IsActive);
        var totalOrders = await _context.Orders.CountAsync();
        var pendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.PendingPayment);
        var paidOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Paid);
        var totalRevenue = await _context.Orders
            .Where(o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Shipped)
            .SumAsync(o => o.TotalAmount);

        return Ok(new DashboardStats
        {
            TotalProducts = totalProducts,
            ActiveProducts = activeProducts,
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            PaidOrders = paidOrders,
            TotalRevenue = totalRevenue
        });
    }

    // ============ Products CRUD ============

    [HttpGet("products")]
    public async Task<ActionResult<IEnumerable<AdminProductDto>>> GetAllProducts()
    {
        var products = await _context.Products.ToListAsync();

        var dtos = products.Select(p => new AdminProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Slug = p.Slug,
            Price = p.Price,
            Currency = p.Currency,
            Stock = p.Stock,
            IsActive = p.IsActive,
            ImageUrl = p.ImageUrl
        });

        return Ok(dtos);
    }

    [HttpPost("products")]
    public async Task<ActionResult<AdminProductDto>> CreateProduct([FromBody] CreateProductRequest request)
    {
        var product = new Product(
            request.Name,
            request.Slug ?? GenerateSlug(request.Name),
            request.Price,
            request.Stock
        );

        await _productRepository.AddAsync(product);

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, new AdminProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Price = product.Price,
            Currency = product.Currency,
            Stock = product.Stock,
            IsActive = product.IsActive,
            ImageUrl = product.ImageUrl
        });
    }

    [HttpGet("products/{id:guid}")]
    public async Task<ActionResult<AdminProductDto>> GetProduct(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return NotFound();

        return Ok(new AdminProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Price = product.Price,
            Currency = product.Currency,
            Stock = product.Stock,
            IsActive = product.IsActive,
            ImageUrl = product.ImageUrl
        });
    }

    [HttpPut("products/{id:guid}")]
    public async Task<ActionResult<AdminProductDto>> UpdateProduct(Guid id, [FromBody] UpdateProductRequest request)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        // Use reflection or direct SQL for updating since we have private setters
        // For simplicity, we'll use EF Core's Entry API
        if (request.Price.HasValue)
        {
            _context.Entry(product).Property("Price").CurrentValue = request.Price.Value;
        }
        if (request.Stock.HasValue)
        {
            _context.Entry(product).Property("Stock").CurrentValue = request.Stock.Value;
        }
        if (request.IsActive.HasValue)
        {
            _context.Entry(product).Property("IsActive").CurrentValue = request.IsActive.Value;
        }
        if (!string.IsNullOrEmpty(request.Name))
        {
            _context.Entry(product).Property("Name").CurrentValue = request.Name;
        }
        if (!string.IsNullOrEmpty(request.ImageUrl))
        {
            _context.Entry(product).Property("ImageUrl").CurrentValue = request.ImageUrl;
        }

        await _context.SaveChangesAsync();

        // Reload to get updated values
        await _context.Entry(product).ReloadAsync();

        return Ok(new AdminProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Price = product.Price,
            Currency = product.Currency,
            Stock = product.Stock,
            IsActive = product.IsActive,
            ImageUrl = product.ImageUrl
        });
    }

    [HttpDelete("products/{id:guid}")]
    public async Task<ActionResult> DeleteProduct(Guid id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // ============ Orders ============

    [HttpGet("orders")]
    public async Task<ActionResult<IEnumerable<AdminOrderDto>>> GetAllOrders()
    {
        var orders = await _context.Orders
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var dtos = orders.Select(o => new AdminOrderDto
        {
            Id = o.Id,
            CustomerEmail = o.CustomerEmail,
            Status = o.Status.ToString(),
            TotalAmount = o.TotalAmount,
            Currency = o.Currency,
            CreatedAt = o.CreatedAt,
            ItemCount = o.Items.Count
        });

        return Ok(dtos);
    }

    [HttpGet("orders/{id:guid}")]
    public async Task<ActionResult<AdminOrderDetailDto>> GetOrder(Guid id)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        return Ok(new AdminOrderDetailDto
        {
            Id = order.Id,
            CustomerEmail = order.CustomerEmail,
            ShippingAddress = order.ShippingAddress,
            Status = order.Status.ToString(),
            TotalAmount = order.TotalAmount,
            Currency = order.Currency,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(i => new OrderItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                TotalPrice = i.TotalPrice
            }).ToList()
        });
    }

    [HttpPut("orders/{id:guid}/status")]
    public async Task<ActionResult> UpdateOrderStatus(Guid id, [FromBody] UpdateOrderStatusRequest request)
    {
        var order = await _context.Orders.FindAsync(id);

        if (order == null)
            return NotFound();

        if (Enum.TryParse<OrderStatus>(request.Status, out var status))
        {
            _context.Entry(order).Property("Status").CurrentValue = status;
            await _context.SaveChangesAsync();
            return Ok();
        }

        return BadRequest("Invalid status");
    }

    // ============ Helpers ============

    private static string GenerateSlug(string name)
    {
        return name.ToLower()
            .Replace(" ", "-")
            .Replace("ä", "ae")
            .Replace("ö", "oe")
            .Replace("ü", "ue")
            .Replace("ß", "ss");
    }
}

// ============ DTOs ============

public class DashboardStats
{
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int PaidOrders { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class AdminProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public decimal Price { get; set; }
    public string Currency { get; set; } = "EUR";
    public int Stock { get; set; }
    public bool IsActive { get; set; }
    public string? ImageUrl { get; set; }
}

public class CreateProductRequest
{
    public required string Name { get; set; }
    public string? Slug { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public class UpdateProductRequest
{
    public string? Name { get; set; }
    public decimal? Price { get; set; }
    public int? Stock { get; set; }
    public bool? IsActive { get; set; }
    public string? ImageUrl { get; set; }
}

public class AdminOrderDto
{
    public Guid Id { get; set; }
    public string CustomerEmail { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "EUR";
    public DateTime CreatedAt { get; set; }
    public int ItemCount { get; set; }
}

public class AdminOrderDetailDto
{
    public Guid Id { get; set; }
    public string CustomerEmail { get; set; } = "";
    public string? ShippingAddress { get; set; }
    public string Status { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "EUR";
    public DateTime CreatedAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

public class UpdateOrderStatusRequest
{
    public required string Status { get; set; }
}
