using Microsoft.AspNetCore.Mvc;
using Shop.Application.Interfaces;
using Stripe;
using Stripe.Checkout;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IProductRepository _productRepository;
    private readonly IConfiguration _configuration;

    public PaymentsController(
        IProductRepository productRepository,
        IConfiguration configuration)
    {
        _productRepository = productRepository;
        _configuration = configuration;
    }

    [HttpPost("create-checkout-session")]
    public async Task<ActionResult> CreateCheckoutSession([FromBody] CreateCheckoutSessionRequest request)
    {
        var stripeSecretKey = _configuration["Stripe:SecretKey"];

        if (string.IsNullOrEmpty(stripeSecretKey))
        {
            return BadRequest("Stripe is not configured");
        }

        StripeConfiguration.ApiKey = stripeSecretKey;

        var lineItems = new List<SessionLineItemOptions>();

        foreach (var item in request.Items)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId);

            if (product == null)
                return BadRequest($"Product {item.ProductId} not found");

            lineItems.Add(new SessionLineItemOptions
            {
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = "eur",
                    UnitAmount = (long)(product.Price * 100), // Stripe uses cents
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = product.Name,
                        Description = $"Premium Süßigkeit aus dem Sweet Shop",
                    },
                },
                Quantity = item.Quantity,
            });
        }

        var options = new SessionCreateOptions
        {
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = lineItems,
            Mode = "payment",
            SuccessUrl = request.SuccessUrl ?? "http://localhost:3000/checkout/success?session_id={CHECKOUT_SESSION_ID}",
            CancelUrl = request.CancelUrl ?? "http://localhost:3000/checkout",
            CustomerEmail = request.CustomerEmail,
            ShippingAddressCollection = new SessionShippingAddressCollectionOptions
            {
                AllowedCountries = new List<string> { "DE", "AT", "CH" },
            },
            Metadata = new Dictionary<string, string>
            {
                { "customer_email", request.CustomerEmail ?? "" },
            },
        };

        var service = new SessionService();
        var session = await service.CreateAsync(options);

        return Ok(new { sessionId = session.Id, url = session.Url });
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> HandleWebhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var stripeWebhookSecret = _configuration["Stripe:WebhookSecret"];

        try
        {
            var stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                stripeWebhookSecret
            );

            switch (stripeEvent.Type)
            {
                case "checkout.session.completed":
                    var session = stripeEvent.Data.Object as Session;
                    // Handle successful payment
                    // Create order, send email, etc.
                    Console.WriteLine($"Payment successful for session: {session?.Id}");
                    break;

                case "payment_intent.payment_failed":
                    var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
                    Console.WriteLine($"Payment failed: {paymentIntent?.Id}");
                    break;
            }

            return Ok();
        }
        catch (StripeException e)
        {
            return BadRequest($"Webhook error: {e.Message}");
        }
    }
}

public class CreateCheckoutSessionRequest
{
    public required List<CheckoutItem> Items { get; set; }
    public string? CustomerEmail { get; set; }
    public string? SuccessUrl { get; set; }
    public string? CancelUrl { get; set; }
}

public class CheckoutItem
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}
