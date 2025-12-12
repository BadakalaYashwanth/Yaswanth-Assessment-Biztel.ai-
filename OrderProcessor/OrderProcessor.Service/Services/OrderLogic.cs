using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderProcessor.Service.Data;
using OrderProcessor.Service.Domain;

namespace OrderProcessor.Service.Services;

public class OrderLogic
{
    private readonly OrderContext _context;
    private readonly ILogger<OrderLogic> _logger;

    public OrderLogic(OrderContext context, ILogger<OrderLogic> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task ProcessFileAsync(string filePath)
    {
        _logger.LogInformation($"Processing file: {filePath}");
        
        string content = "";
        try 
        {
             content = await File.ReadAllTextAsync(filePath);
        }
        catch (IOException)
        {
            // Should be handled by retries in the caller, but if it leaks here rethrow
            throw;
        }

        // 1. Parsing
        OrderDto? dto = null;
        try 
        {
            dto = JsonSerializer.Deserialize<OrderDto>(content);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning($"Corrupted JSON in {filePath}: {ex.Message}");
            await RecordInvalidOrder(filePath, "Corrupted JSON", content);
            return;
        }

        if (dto == null)
        {
             await RecordInvalidOrder(filePath, "Empty JSON", content);
             return;
        }

        // 2. Validation
        if (string.IsNullOrWhiteSpace(dto.CustomerName))
        {
            await RecordInvalidOrder(filePath, "Missing CustomerName", content);
            return;
        }
        if (dto.TotalAmount < 0)
        {
            await RecordInvalidOrder(filePath, "Negative TotalAmount", content);
            return;
        }

        // 3. Idempotency Check
        bool exists = await _context.Orders.AnyAsync(o => o.OrderId == dto.OrderId);
        if (exists)
        {
            _logger.LogInformation($"Duplicate OrderId detected: {dto.OrderId}. Skipping.");
            return;
        }

        // 4. Business Rules
        bool isHighValue = dto.TotalAmount > 1000;

        // 5. Persistence
        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderId = dto.OrderId,
            CustomerName = dto.CustomerName,
            OrderDate = dto.OrderDate,
            TotalAmount = dto.TotalAmount,
            IsHighValue = isHighValue,
            ItemsJson = JsonSerializer.Serialize(dto.Items)
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();
        _logger.LogInformation($"Order {order.OrderId} saved. HighValue: {isHighValue}");
    }

    private async Task RecordInvalidOrder(string filePath, string reason, string content)
    {
        var invalid = new InvalidOrder
        {
            FileName = Path.GetFileName(filePath),
            Reason = reason,
            ContentSnippet = content.Length > 200 ? content.Substring(0, 200) : content,
            ProcessedAt = DateTime.UtcNow
        };
        _context.InvalidOrders.Add(invalid);
        await _context.SaveChangesAsync();
    }
}

// DTO helper
public class OrderDto
{
    public Guid OrderId { get; set; }
    public string? CustomerName { get; set; }
    public DateTime OrderDate { get; set; }
    public string[]? Items { get; set; }
    public double TotalAmount { get; set; }
}
