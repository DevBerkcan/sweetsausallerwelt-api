using Shop.Infrastructure;
using Shop.Infrastructure.Persistence;
using Shop.Domain.Entities;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Sweet Shop API", Version = "v1" });
});

// Add Infrastructure (DbContext, Repositories)
builder.Services.AddInfrastructure(builder.Configuration);

// CORS for Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",  // Next.js dev
                "https://localhost:3000"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Seed Database
await SeedDatabase(app);

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Sweet Shop API v1"));
}

app.UseCors("AllowFrontend");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Seed Method
static async Task SeedDatabase(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

    await context.Database.EnsureCreatedAsync();

    if (!context.Products.Any())
    {
        var p1 = new Product("Ramadankalender 2026 - Halal Süßigkeiten", "ramadankalender-2026", 59.90m, 500);
        p1.UpdateImageUrl("https://sweetsausallerwelt.de/cdn/shop/files/05_v2.png?v=1769164037&width=800");

        var p2 = new Product("Dubai Mytcha Schokolade - Raspberry", "dubai-schokolade-raspberry", 14.90m, 200);
        p2.UpdateImageUrl("https://sweetsausallerwelt.de/cdn/shop/files/Design_ohne_Titel_1.png?v=1769175181&width=400"); // Using logo as placeholder if specific img not found

        var p3 = new Product("Dubai Mytcha Schokolade - Classic", "dubai-schokolade-classic", 14.90m, 200);
        var p4 = new Product("Asia Box (Premium)", "asia-box-premium", 39.90m, 100);
        var p5 = new Product("USA Box (Bestseller)", "usa-box-bestseller", 34.90m, 150);
        var p6 = new Product("Sauerste Bonbons der Welt - Mix", "sauerste-bonbons", 9.90m, 300);
        var p7 = new Product("Labuchoc Premium Schokolade", "labuchoc-premium", 12.50m, 120);

        context.Products.AddRange(new[] { p1, p2, p3, p4, p5, p6, p7 });
        await context.SaveChangesAsync();
    }
}
