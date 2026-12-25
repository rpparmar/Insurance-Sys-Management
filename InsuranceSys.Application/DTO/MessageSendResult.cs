namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Outcome of a settings test. The error text never includes a secret, a message body, or a full phone number.
    /// </summary>
    public sealed class MessageSendResult
    {
        /// <summary>True when the gateway accepted the settings test.</summary>
        public bool Success { get; private init; }

        /// <summary>Safe failure text. Empty when <see cref="Success"/> is true.</summary>
        public string ErrorMessage { get; private init; } = string.Empty;

        /// <summary>Provider key used for the call. Empty for email.</summary>
        public string? ProviderKey { get; private init; }

        /// <summary>Provider message id when the provider returned one.</summary>
        public string? ProviderMessageId { get; private init; }

        /// <summary>True when a later automatic run may retry this failure.</summary>
        public bool IsRetryable { get; private init; }

        /// <summary>A successful settings test.</summary>
        public static MessageSendResult Succeeded() => new() { Success = true };

        /// <summary>A successful send that recorded the provider key and message id.</summary>
        public static MessageSendResult Succeeded(string? providerKey, string? providerMessageId) => new()
        {
            Success = true,
            ProviderKey = providerKey,
            ProviderMessageId = providerMessageId
        };

        /// <summary>A settings test that did not leave this application or was rejected by the gateway.</summary>
        public static MessageSendResult Failed(string errorMessage) => new()
        {
            Success = false,
            ErrorMessage = errorMessage
        };

        /// <summary>A failed send that recorded retry information for the notification log.</summary>
        public static MessageSendResult Failed(string errorMessage, string? providerKey, bool isRetryable) => new()
        {
            Success = false,
            ErrorMessage = errorMessage,
            ProviderKey = providerKey,
            IsRetryable = isRetryable
        };
    }
}
