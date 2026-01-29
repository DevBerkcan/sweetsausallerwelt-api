using Microsoft.AspNetCore.Mvc;
using SweetShop.API.Models;

namespace SweetShop.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private static readonly List<Product> Products = new()
        {
            new Product { Id = 1, Name = "American Dream Box XL", Price = 49.99m, ImageUrl = "https://via.placeholder.com/150" },
            new Product { Id = 2, Name = "Mystery Box", Price = 29.99m, ImageUrl = "https://via.placeholder.com/150" },
            new Product { Id = 3, Name = "Takis Fuego", Price = 5.99m, ImageUrl = "https://via.placeholder.com/150" }
        };

        [HttpGet]
        public ActionResult<IEnumerable<Product>> GetProducts()
        {
            return Ok(Products);
        }
    }
}
