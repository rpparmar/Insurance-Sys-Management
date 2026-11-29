namespace InsuranceSys.Application.DTO;

/// <summary>Posted identity of the review row. Message text is not accepted from the browser.</summary>
public sealed class ReminderSendCommand
{
    /// <summary>Creates a send command from the row the user clicked.</summary>
    public ReminderSendCommand(string encryptedCustomerId, string occasion, int? policyId)
    {
        EncryptedCustomerId = encryptedCustomerId ?? string.Empty;
        Occasion = occasion ?? string.Empty;
        PolicyId = policyId;
    }

    /// <summary>Encrypted customer id from the review row.</summary>
    public string EncryptedCustomerId { get; }

    /// <summary>Due, Birthday, or Anniversary.</summary>
    public string Occasion { get; }

    /// <summary>Policy id when the row is a due policy.</summary>
    public int? PolicyId { get; }
}
