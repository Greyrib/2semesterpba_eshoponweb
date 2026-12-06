using InventoryManagementMicroservice.Data;
using InventoryManagementMicroservice.RabbitMQ;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<InventoryContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("InventoryConnection")));
builder.Services.AddScoped<IInventoryRepository, EfInventoryRepository>();

builder.Services.Configure<InventoryBrokerOptions>(builder.Configuration.GetSection("Messaging"));
builder.Services.AddHostedService<InventoryMessageWorker>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<InventoryContext>();
    await InventoryContextSeed.SeedAsync(context, app.Logger);
}

app.Logger.LogInformation("InventoryManagementMicroservice started, listening on '{DecrementQueue}' and '{Queries}'",
    InventoryMessagingConstants.DecrementStockQueue, InventoryMessagingConstants.QueriesQueue);

app.Run();

public partial class Program { }
