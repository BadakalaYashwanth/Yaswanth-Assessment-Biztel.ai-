using System.ComponentModel.DataAnnotations;

namespace OrderProcessor.Service.Domain;

public class Order
{
    [Key]
    public Guid Id { get; set; } // Internal ID
    public Guid OrderId { get; set; } // External ID from JSON
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public double TotalAmount { get; set; }
    public bool IsHighValue { get; set; }
    public string ItemsJson { get; set; } = "[]"; // Serialized items for simplicity in SQLite
}

public class InvalidOrder
{
    [Key]
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string ContentSnippet { get; set; } = string.Empty; // Store a bit of the bad content
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
