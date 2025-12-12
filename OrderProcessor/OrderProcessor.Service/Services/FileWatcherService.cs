using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrderProcessor.Service.Services;

public class FileWatcherService : BackgroundService
{
    private readonly ILogger<FileWatcherService> _logger;
    private readonly OrderQueue _queue;
    private readonly string _directoryToWatch;
    private FileSystemWatcher? _watcher;

    public FileWatcherService(ILogger<FileWatcherService> logger, OrderQueue queue, IConfiguration config)
    {
        _logger = logger;
        _queue = queue;
        _directoryToWatch = config.GetValue<string>("IncomingDirectory") ?? "./IncomingOrders";
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Directory.CreateDirectory(_directoryToWatch);

        _watcher = new FileSystemWatcher(_directoryToWatch);
        _watcher.Filter = "*.json";
        _watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime;
        
        _watcher.Created += OnCreated;
        _watcher.Renamed += OnCreated; // Treat rename as new file arrival
        _watcher.Error += OnError;

        _watcher.EnableRaisingEvents = true;

        _logger.LogInformation($"FileWatcherService started, monitoring: {_directoryToWatch}");

        // Keep the service alive
        var tcs = new TaskCompletionSource();
        stoppingToken.Register(() => tcs.TrySetCanceled());
        return tcs.Task;
    }

    private void OnCreated(object sender, FileSystemEventArgs e)
    {
        _logger.LogInformation($"New file detected: {e.FullPath}");
        _queue.Enqueue(e.FullPath);
    }

    private void OnError(object sender, ErrorEventArgs e)
    {
        _logger.LogError(e.GetException(), "FileSystemWatcher error");
    }

    public override void Dispose()
    {
        _watcher?.Dispose();
        base.Dispose();
    }
}
