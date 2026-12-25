namespace InsuranceSys.Application.DTO;

/// <summary>
/// Outcome of one provider call. Never carries a response body, credential, or full phone number.
/// </summary>
public sealed class ProviderSendResult
{
    /// <summary>True when the provider accepted the message.</summary>
    public bool Success { get; init; }

    /// <summary>Provider message or request id when the provider returned one.</summary>
    public string? ProviderMessageId { get; init; }

    /// <summary>Short provider or local error code.</summary>
    public string? ErrorCode { get; init; }

    /// <summary>Safe failure text for the log and the settings page.</summary>
    public string SafeErrorMessage { get; init; } = string.Empty;

    /// <summary>True when a later automatic run may retry this failure.</summary>
    public bool IsRetryable { get; init; }

    /// <summary>A successful provider accept.</summary>
    public static ProviderSendResult Succeeded(string? providerMessageId) => new()
    {
        Success = true,
        ProviderMessageId = providerMessageId
    };

    /// <summary>A failed provider call with a safe message.</summary>
    public static ProviderSendResult Failed(string errorCode, string safeErrorMessage, bool isRetryable) => new()
    {
        Success = false,
        ErrorCode = errorCode,
        SafeErrorMessage = safeErrorMessage,
        IsRetryable = isRetryable
    };
}
