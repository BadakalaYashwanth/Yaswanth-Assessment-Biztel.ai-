using System.Threading.Channels;

namespace OrderProcessor.Service.Services;

public class OrderQueue
{
    private readonly Channel<string> _channel;

    public OrderQueue()
    {
        // Unbounded for simplicity, but could be bounded for backpressure
        _channel = Channel.CreateUnbounded<string>();
    }

    public void Enqueue(string filePath)
    {
        _channel.Writer.TryWrite(filePath);
    }

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}
