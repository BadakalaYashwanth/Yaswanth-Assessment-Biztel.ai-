using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using OrderProcessor.Service.Data;
using OrderProcessor.Service.Services;

var host = Host.CreateDefaultBuilder(args)
    .UseWindowsService() // For running as a Windows Service
    .ConfigureServices((context, services) =>
    {
        services.AddDbContext<OrderContext>();
        
        services.AddSingleton<OrderQueue>();
        services.AddScoped<OrderLogic>();
        
        services.AddHostedService<FileWatcherService>();
        services.AddHostedService<OrderProcessorWorker>();
    })
    .Build();

// Ensure DB is created
using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderContext>();
    db.Database.EnsureCreated();
}

await host.RunAsync();
