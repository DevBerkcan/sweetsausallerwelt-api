using Microsoft.AspNetCore.Mvc;
using Shop.Application.DTOs;
using Shop.Application.Interfaces;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _productRepository;

    public ProductsController(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll()
    {
        var products = await _productRepository.GetAllAsync();

        var productDtos = products.Select(p => new ProductDto(
            p.Id,
            p.Name,
            p.Slug,
            p.Price,
            p.Currency,
            p.ImageUrl
        ));

        return Ok(productDtos);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> GetById(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return NotFound();

        var dto = new ProductDto(
            product.Id,
            product.Name,
            product.Slug,
            product.Price,
            product.Currency,
            product.ImageUrl
        );

        return Ok(dto);
    }

    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<ProductDto>> GetBySlug(string slug)
    {
        var product = await _productRepository.GetBySlugAsync(slug);

        if (product == null)
            return NotFound();

        var dto = new ProductDto(
            product.Id,
            product.Name,
            product.Slug,
            product.Price,
            product.Currency,
            product.ImageUrl
        );

        return Ok(dto);
    }
}
