using System.Net;
using System.Net.Sockets;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Shared HTTPS and public-address checks used by every messaging adapter.
/// </summary>
internal static class OutboundGatewayGuard
{
    /// <summary>
    /// Accepts only an absolute HTTPS URL with no credentials whose host resolves to public addresses.
    /// </summary>
    public static async Task<bool> IsAllowedGatewayAsync(Uri gateway, CancellationToken cancellationToken)
    {
        if (!string.Equals(gateway.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || !string.IsNullOrEmpty(gateway.UserInfo)
            || string.IsNullOrWhiteSpace(gateway.IdnHost))
        {
            return false;
        }

        if (IPAddress.TryParse(gateway.IdnHost, out var literal))
            return !IsBlockedAddress(literal);

        IPAddress[] addresses;
        try
        {
            addresses = await Dns.GetHostAddressesAsync(gateway.IdnHost, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SocketException or ArgumentException)
        {
            return false;
        }

        return addresses.Length > 0 && addresses.All(address => !IsBlockedAddress(address));
    }

    /// <summary>
    /// True when <paramref name="gateway"/> is HTTPS, public, and its host is on <paramref name="allowedHosts"/>.
    /// </summary>
    public static async Task<bool> IsAllowedFixedHostAsync(
        Uri gateway,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken)
    {
        if (!allowedHosts.Contains(gateway.IdnHost))
            return false;

        return await IsAllowedGatewayAsync(gateway, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Rejects loopback, link-local, private, and other non-public addresses.</summary>
    public static bool IsBlockedAddress(IPAddress address)
    {
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
            return true;

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast)
                return true;

            var bytes = address.GetAddressBytes();
            return (bytes[0] & 0xFE) == 0xFC;
        }

        var ipv4 = address.GetAddressBytes();
        if (ipv4.Length != 4)
            return true;

        return ipv4[0] == 0
            || ipv4[0] == 10
            || ipv4[0] == 127
            || (ipv4[0] == 100 && ipv4[1] >= 64 && ipv4[1] <= 127)
            || (ipv4[0] == 169 && ipv4[1] == 254)
            || (ipv4[0] == 172 && ipv4[1] >= 16 && ipv4[1] <= 31)
            || (ipv4[0] == 192 && ipv4[1] == 168)
            || (ipv4[0] == 192 && ipv4[1] == 0 && ipv4[2] == 0)
            || (ipv4[0] == 192 && ipv4[1] == 0 && ipv4[2] == 2)
            || ipv4[0] >= 224;
    }
}
