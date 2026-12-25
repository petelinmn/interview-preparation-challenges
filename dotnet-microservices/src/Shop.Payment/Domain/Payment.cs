namespace Shop.Payment.Domain;

public enum PaymentStatus { Succeeded, Declined, GatewayUnavailable, Refunded }

public sealed class PaymentRecord
{
    public Guid OrderId { get; set; }
    public long AmountCents { get; set; }
    public PaymentStatus Status { get; set; }
    public string? Reason { get; set; }
    public string? Reference { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public bool Charged => Status is PaymentStatus.Succeeded or PaymentStatus.Refunded;
}
