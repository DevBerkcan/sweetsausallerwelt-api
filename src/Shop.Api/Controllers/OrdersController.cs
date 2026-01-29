using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs;
using Shop.Application.Interfaces;
using Shop.Domain.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;

    public OrdersController(
        IOrderRepository orderRepository,
        IProductRepository productRepository)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto createOrderDto)
    {
        if (createOrderDto.Items == null || !createOrderDto.Items.Any())
            return BadRequest("Order must contain at least one item");

        var order = new Order(createOrderDto.CustomerEmail, null);

        foreach (var item in createOrderDto.Items)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId);

            if (product == null)
                return BadRequest($"Product {item.ProductId} not found");

            if (product.Stock < item.Quantity)
                return BadRequest($"Insufficient stock for {product.Name}");

            order.AddItem(product, item.Quantity);
            product.DecrementStock(item.Quantity);
        }

        await _orderRepository.AddAsync(order);

        var dto = new OrderDto(order.Id, order.Status.ToString(), order.TotalAmount);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, dto);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> GetById(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);

        if (order == null)
            return NotFound();

        var dto = new OrderDto(order.Id, order.Status.ToString(), order.TotalAmount);

        return Ok(dto);
    }

    [HttpPost("{id:guid}/pay")]
    public async Task<ActionResult<OrderDto>> MarkAsPaid(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);

        if (order == null)
            return NotFound();

        order.MarkAsPaid();
        await _orderRepository.UpdateAsync(order);

        var dto = new OrderDto(order.Id, order.Status.ToString(), order.TotalAmount);

        return Ok(dto);
    }
}
