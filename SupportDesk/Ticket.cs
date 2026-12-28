using System.Text.Json.Serialization;

namespace SupportDesk;

public class Ticket
{
    public int Id { get; set; }
    public required string Text { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public TicketCategory? Category { get; set; }
    public TicketPriority? Priority { get; set; }
    public string? Summary { get; set; }
    [JsonIgnore]
    public float[]? Embedding { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<TicketCategory>))]
public enum TicketCategory { Payment, Shipping, Product, Account, Other }

[JsonConverter(typeof(JsonStringEnumConverter<TicketPriority>))]
public enum TicketPriority { Low, Medium, High }

public record TicketAnalysis(TicketCategory Category, TicketPriority Priority, string Summary);
