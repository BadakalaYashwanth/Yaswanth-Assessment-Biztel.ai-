using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using OrderProcessor.Service.Data;
using OrderProcessor.Service.Services;
using Xunit;

namespace OrderProcessor.Tests;

public class OrderValidationTests
{
    private OrderContext GetInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<OrderContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;
        
        var ctx = new OrderContext(options);
        ctx.Database.OpenConnection();
        ctx.Database.EnsureCreated();
        return ctx;
    }

    [Fact]
    public async Task ProcessFileAsync_ValidOrder_SavesToOrders()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var logger = new Mock<ILogger<OrderLogic>>();
        var logic = new OrderLogic(context, logger.Object);

        var order = new { OrderId = Guid.NewGuid(), CustomerName = "Test", TotalAmount = 100.0, OrderDate = DateTime.Now };
        string json = JsonSerializer.Serialize(order);
        string path = "valid.json";
        
        await File.WriteAllTextAsync(path, json);

        // Act
        await logic.ProcessFileAsync(path);

        // Assert
        Assert.Single(context.Orders);
        Assert.Equal(order.OrderId, context.Orders.First().OrderId);
        
        // Cleanup
        File.Delete(path);
    }

    [Fact]
    public async Task ProcessFileAsync_NegativeAmount_SavesToInvalidOrders()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var logger = new Mock<ILogger<OrderLogic>>();
        var logic = new OrderLogic(context, logger.Object);

        var order = new { OrderId = Guid.NewGuid(), CustomerName = "Test", TotalAmount = -10.0 };
        string json = JsonSerializer.Serialize(order);
        string path = "invalid.json";
        
        await File.WriteAllTextAsync(path, json);

        // Act
        await logic.ProcessFileAsync(path);

        // Assert
        Assert.Empty(context.Orders);
        Assert.Single(context.InvalidOrders);
        Assert.Contains("Negative TotalAmount", context.InvalidOrders.First().Reason);
        
        // Cleanup
        File.Delete(path);
    }

    [Fact]
    public async Task ProcessFileAsync_Duplicate_IdempotencyWorks()
    {
        // Arrange
        using var context = GetInMemoryContext();
        var logger = new Mock<ILogger<OrderLogic>>();
        var logic = new OrderLogic(context, logger.Object);

        var id = Guid.NewGuid();
        var order = new { OrderId = id, CustomerName = "Test", TotalAmount = 100.0 };
        string json = JsonSerializer.Serialize(order);
        string path = "duplicate.json";
        
        await File.WriteAllTextAsync(path, json);

        // Act
        await logic.ProcessFileAsync(path); // First time
        await logic.ProcessFileAsync(path); // Second time

        // Assert
        Assert.Single(context.Orders); // Still one
        
        // Cleanup
        File.Delete(path);
    }
}
