using DemoApp;
using DemoApp.Components;
using DemoApp.Models;
using Exchange56.EntityFrameworkCore.EventSource;
using Exchange56.EntityFrameworkCore.EventSource.Console;
using Exchange56.EntityFrameworkCore.EventSource.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Create the event publisher (console-based)
var eventPublisher = new ConsoleDataEventPublisher();

// Add services to the container
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register the event publisher in the DI container
builder.Services.AddSingleton<IDataEventPublisher>(eventPublisher);

// Add DbContextFactory for DemoDbContext
builder.Services.AddDbContextFactory<DemoDbContext>(options =>
{
    options.UseInMemoryDatabase(databaseName: "DemoDatabase");
}, ServiceLifetime.Scoped);

var app = builder.Build();

// Initialize database with sample data
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<DemoDbContext>>();
    using var context = factory.CreateDbContext();

    // Dispose and recreate with event publisher
    var contextWithPublisher = new DemoDbContext(
        new DbContextOptionsBuilder<DemoDbContext>()
            .UseInMemoryDatabase(databaseName: "DemoDatabase")
            .Options,
        eventPublisher);

    var products = contextWithPublisher.Set<Product>().ToList();

    // Only seed if database is empty
    if (products.Count == 0)
    {
        Console.WriteLine("\n--- Seeding Database with Sample Data ---\n");

        var product1 = new Product 
        { 
            Id = 1,
            Name = "Laptop", 
            Description = "High-performance laptop",
            Price = 1299.99m,
            StockQuantity = 10
        };

        var product2 = new Product 
        { 
            Id = 2,
            Name = "Mouse", 
            Description = "Wireless mouse",
            Price = 29.99m,
            StockQuantity = 50
        };

        var product3 = new Product
        {
            Id = 3,
            Name = "Keyboard",
            Description = "Mechanical keyboard",
            Price = 149.99m,
            StockQuantity = 25
        };

        contextWithPublisher.Set<Product>().Add(product1);
        contextWithPublisher.Set<Product>().Add(product2);
        contextWithPublisher.Set<Product>().Add(product3);
        contextWithPublisher.SaveChanges();
    }

    contextWithPublisher.Dispose();
}

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
