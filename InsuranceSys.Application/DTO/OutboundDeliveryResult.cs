namespace InsuranceSys.Application.DTO;

/// <summary>Result of one call to the agency email or SMS gateway.</summary>
public sealed class OutboundDeliveryResult
{
    /// <summary>True when the gateway accepted the message.</summary>
    public bool Succeeded { get; init; }

    /// <summary>Short reason safe to store. Never a secret, message body, or full phone number.</summary>
    public string? FailureReason { get; init; }

    /// <summary>A successful delivery.</summary>
    public static OutboundDeliveryResult Success() => new() { Succeeded = true };

    /// <summary>A delivery that did not leave the gateway.</summary>
    public static OutboundDeliveryResult Fail(string reason) => new() { Succeeded = false, FailureReason = reason };
}
