using System.Text.Json;
using OrderProcessor.Shared;

namespace OrderProcessor.Generator;

public class GeneratorService
{
    private readonly Random _random = new();

    public async Task GenerateAsync(Options options)
    {
        Console.WriteLine($"Starting generation: {options.Count} files, Type: {options.Type}");
        Directory.CreateDirectory(options.OutputDirectory);

        for (int i = 0; i < options.Count; i++)
        {
            var fileName = $"order_{DateTime.Now:yyyyMMddHHmmss}_{i}_{options.Type}.json";
            var filePath = Path.Combine(options.OutputDirectory, fileName);

            try
            {
                if (options.LockDurationMs > 0)
                {
                    // Simulate lock by opening with Share.None
                    using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
                    await WriteContentAsync(stream, options.Type);
                    Console.WriteLine($"Created locked file: {fileName}. unlocking in {options.LockDurationMs}ms");
                    await Task.Delay(options.LockDurationMs);
                }
                else
                {
                    await File.WriteAllTextAsync(filePath, GenerateContent(options.Type));
                    Console.WriteLine($"Created: {fileName}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating {fileName}: {ex.Message}");
            }

            if (options.DelayMs > 0)
            {
                await Task.Delay(options.DelayMs);
            }
        }
    }

    private string GenerateContent(string type)
    {
        return type.ToLower() switch
        {
            "invalid" => JsonSerializer.Serialize(GenerateInvalidOrder()),
            "corrupt" => "{ \"OrderId\": \"Truncated JSON...",
            _ => JsonSerializer.Serialize(GenerateValidOrder())
        };
    }

    private async Task WriteContentAsync(Stream stream, string type)
    {
        using var writer = new StreamWriter(stream);
        await writer.WriteAsync(GenerateContent(type));
        await writer.FlushAsync();
    }

    private Order GenerateValidOrder()
    {
        return new Order
        {
            OrderId = Guid.NewGuid(),
            CustomerName = $"Customer {_random.Next(1000)}",
            OrderDate = DateTime.UtcNow,
            TotalAmount = _random.Next(100, 5000),
            Items = new List<OrderItem>
            {
                new() { ProductId = 1, ProductName = "Widget", Quantity = 1, UnitPrice = 100 }
            }
        };
    }

    private Order GenerateInvalidOrder()
    {
        var order = GenerateValidOrder();
        order.TotalAmount = -50; // Invalid rule
        order.CustomerName = ""; // Invalid rule
        return order;
    }
}
