using ContosoPizza.Data;
using ContosoPizza.Models;
using ContosoPizza.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ContosoPizzaContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ContosoPizzaDb")));
builder.Services.AddHttpClient<IExternalProductService, ExternalProductService>(client =>
{
    client.BaseAddress = new Uri("https://dummyjson.com/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddSingleton<Action<Order>>(services =>
{
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("OrderConfirmation");
    return order => logger.LogInformation(
        "Order #{OrderId} confirmed for {Customer}, total {Total}",
        order.Id,
        order.Customer?.Name ?? "guest",
        order.Total);
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ContosoPizzaContext>();
    await SeedData.InitializeAsync(context);
}

app.UseHttpsRedirection();

app.UseDefaultFiles();  
app.UseStaticFiles();    

app.UseAuthorization();

app.MapControllers();

app.Run();