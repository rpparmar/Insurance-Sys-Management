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

        /// <summary>A successful settings test.</summary>
        public static MessageSendResult Succeeded() => new() { Success = true };

        /// <summary>A settings test that did not leave this application or was rejected by the gateway.</summary>
        public static MessageSendResult Failed(string errorMessage) => new()
        {
            Success = false,
            ErrorMessage = errorMessage
        };
    }
}
