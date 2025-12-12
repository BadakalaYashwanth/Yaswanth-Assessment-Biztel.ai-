using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrderProcessor.Service.Services;

public class OrderProcessorWorker : BackgroundService
{
    private readonly OrderQueue _queue;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OrderProcessorWorker> _logger;

    public OrderProcessorWorker(OrderQueue queue, IServiceProvider serviceProvider, ILogger<OrderProcessorWorker> logger)
    {
        _queue = queue;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OrderProcessorWorker started.");

        await foreach (var filePath in _queue.ReadAllAsync(stoppingToken))
        {
            try 
            {
                await ProcessWithRetryAsync(filePath, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to process file after retries: {filePath}");
            }
        }
    }

    private async Task ProcessWithRetryAsync(string filePath, CancellationToken ct)
    {
        const int MaxRetries = 5;
        int delay = 500;

        for (int i = 0; i < MaxRetries; i++)
        {
            try 
            {
                // Create a scope for the scoped OrderLogic and DbContext
                using (var scope = _serviceProvider.CreateScope())
                {
                    var logic = scope.ServiceProvider.GetRequiredService<OrderLogic>();
                    await logic.ProcessFileAsync(filePath);
                }
                return; // Success
            }
            catch (IOException ex) // Locked file or sharing violation
            {
                _logger.LogWarning($"File locked: {filePath}. Retrying {i+1}/{MaxRetries} in {delay}ms...");
                await Task.Delay(delay, ct);
                delay *= 2; // Exponential backoff
            }
            catch (Exception ex)
            {
                // Logic errors are handled inside ProcessFileAsync (like JSON error), 
                // but if something else throws, log and break loop? 
                // Actually OrderLogic catches JSON errors. 
                // Start failure? Db connection?
                _logger.LogError(ex, "Unexpected error during processing.");
                throw;
            }
        }
        _logger.LogError($"Gave up on file: {filePath}");
    }
}
