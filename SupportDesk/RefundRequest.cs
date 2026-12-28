using System.Text.Json.Serialization;

namespace SupportDesk;

public class RefundRequest
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public required string Reason { get; set; }
    public RefundStatus Status { get; set; } = RefundStatus.Pending;
}

[JsonConverter(typeof(JsonStringEnumConverter<RefundStatus>))]
public enum RefundStatus { Pending, Approved, Rejected }