using System.Security.Cryptography;
using System.Text.Json;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Utility;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Encrypts and decrypts provider field dictionaries. Secrets stay ciphertext at rest.
/// </summary>
internal static class ProviderConfigProtector
{
    /// <summary>Decrypts the stored JSON. An empty value becomes an empty dictionary.</summary>
    public static Dictionary<string, string> Unprotect(string? cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var json = Cryptography.DecryptUtf16(cipherText);
        var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        return parsed == null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(parsed, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Encrypts the dictionary. An empty dictionary stores null.</summary>
    public static string? Protect(IReadOnlyDictionary<string, string> values)
    {
        if (values.Count == 0)
            return null;

        return Cryptography.EncryptUtf16(JsonSerializer.Serialize(values));
    }

    /// <summary>
    /// Builds the decrypted config for one send. Generic SMS uses the legacy URL and API key columns.
    /// </summary>
    public static Dictionary<string, string> BuildSendConfig(
        AgencyCommunicationSettingsEntity settings,
        NotificationChannel channel)
    {
        if (channel == NotificationChannel.Sms
            && string.Equals(settings.SmsProviderKey, Constants.CommunicationSettings.GenericProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["gatewayUrl"] = settings.SmsGatewayUrl ?? string.Empty,
                ["apiKey"] = UnprotectSecret(settings.SmsApiKeyProtected)
            };
        }

        var cipher = channel == NotificationChannel.WhatsApp
            ? settings.WhatsAppProviderConfigProtected
            : settings.SmsProviderConfigProtected;
        return Unprotect(cipher);
    }

    /// <summary>Decrypts one secret. Empty ciphertext stays empty.</summary>
    public static string UnprotectSecret(string? cipherText)
    {
        if (string.IsNullOrEmpty(cipherText))
            return string.Empty;

        return Cryptography.DecryptUtf16(cipherText);
    }

    /// <summary>True when decrypt failed because the ciphertext or key is unusable.</summary>
    public static bool IsDecryptFailure(Exception exception)
        => exception is CryptographicException or FormatException or ArgumentException or JsonException;
}
