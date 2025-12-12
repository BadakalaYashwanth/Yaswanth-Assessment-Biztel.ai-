using System.Text.Json;
using CommandLine;

namespace OrderProcessor.Generator;

public class Program
{
    public static async Task Main(string[] args)
    {
        await Parser.Default.ParseArguments<Options>(args)
            .WithParsedAsync(RunOptions);
    }

    private static async Task RunOptions(Options opts)
    {
        Console.WriteLine($"Starting generation of {opts.Count} files to {opts.OutputDirectory}...");
        
        Directory.CreateDirectory(opts.OutputDirectory);

        var random = new Random();

        for (int i = 0; i < opts.Count; i++)
        {
            try 
            {
                string fileName = $"order_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid()}.json";
                string content = "";

                if (opts.GenerateCorrupt && i % 4 == 0) // 25% chance if flag is set
                {
                    content = "{ \"OrderId\": \"broken... ";
                    Console.WriteLine($"[Gen] Creating Corrupted: {fileName}");
                }
                else if (opts.GenerateInvalid && i % 4 == 0) // 25% chance
                {
                    // Invalid: Negative amount or missing name
                    var order = new 
                    {
                        OrderId = Guid.NewGuid(),
                        CustomerName = "", // Invalid
                        OrderDate = DateTime.UtcNow,
                        TotalAmount = -50.00 // Invalid
                    };
                    content = JsonSerializer.Serialize(order, new JsonSerializerOptions { WriteIndented = true });
                    Console.WriteLine($"[Gen] Creating Invalid: {fileName}");
                }
                else
                {
                    // Valid
                    var order = new 
                    {
                        OrderId = Guid.NewGuid(),
                        CustomerName = $"Customer {random.Next(1, 1000)}",
                        OrderDate = DateTime.UtcNow,
                        Items = new[] { "Item A", "Item B" },
                        TotalAmount = random.Next(10, 2000) + random.NextDouble() // Could be high value > 1000
                    };
                    content = JsonSerializer.Serialize(order, new JsonSerializerOptions { WriteIndented = true });
                   // Console.WriteLine($"[Gen] Creating Valid: {fileName}"); 
                }

                string fullPath = Path.Combine(opts.OutputDirectory, fileName);
                
                // Write file
                if (opts.LockDurationMs > 0)
                {
                    // Open with exclusive access to simulate locking
                    using (var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    using (var writer = new StreamWriter(fs))
                    {
                        await writer.WriteAsync(content);
                        await writer.FlushAsync();
                        Console.WriteLine($"[Gen] Writing (Locked for {opts.LockDurationMs}ms): {fileName}");
                        await Task.Delay(opts.LockDurationMs);
                    }
                }
                else
                {
                    await File.WriteAllTextAsync(fullPath, content);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating file: {ex.Message}");
            }

            if (opts.DelayMs > 0)
                await Task.Delay(opts.DelayMs);
        }

        Console.WriteLine("Generation complete.");
    }
}
