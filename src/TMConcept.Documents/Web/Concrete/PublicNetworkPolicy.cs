using System.Net;
using System.Net.Sockets;

namespace TMConcept.Documents.Web;

/// <summary>
/// Only the public internet: refused are 0/8, 10/8, 127/8, 100.64/10 (shared address space), 169.254/16 (link-local, the cloud metadata
/// address among them), 172.16/12, 192.168/16, 192.0.0/24, 198.18/15 and everything from 224 on; for IPv6 the unspecified and loopback
/// addresses, link-local, site-local, multicast and unique local (fc00::/7). An IPv4 address mapped into IPv6 is judged as IPv4.
/// </summary>
public sealed class PublicNetworkPolicy : NetworkAddressPolicyBase
{
    /// <inheritdoc />
    public override bool IsPublic(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return !(b[0] is 0 or 10 or 127 || b[0] >= 224
                || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                || (b[0] == 169 && b[1] == 254)
                || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168)
                || (b[0] == 192 && b[1] == 0 && b[2] == 0)
                || (b[0] == 198 && b[1] is 18 or 19));
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var b = address.GetAddressBytes();
            return !(IPAddress.IPv6None.Equals(address) || IPAddress.IPv6Loopback.Equals(address) || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal
                || address.IsIPv6Multicast || (b[0] & 0xFE) == 0xFC);
        }

        return false;
    }
}
