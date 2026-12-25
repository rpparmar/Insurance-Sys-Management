using InsuranceSys.Application;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Fails startup when a Messaging value is outside the allowed range.
/// </summary>
public sealed class MessagingOptionsValidator : IValidateOptions<MessagingOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, MessagingOptions options)
    {
        if (options == null)
            return ValidateOptionsResult.Fail("Messaging settings are missing.");

        if (string.IsNullOrWhiteSpace(options.DefaultCountryCode)
            || options.DefaultCountryCode.Any(character => !char.IsDigit(character)))
        {
            return ValidateOptionsResult.Fail("Messaging:DefaultCountryCode must be digits.");
        }

        return ValidateOptionsResult.Success;
    }
}
