using System.Net;

namespace TMConcept.Documents.Web;

/// <summary>The host name part of the address policy: a literal address is judged by <see cref="IsPublic"/>, a name by its form.</summary>
public abstract class NetworkAddressPolicyBase : INetworkAddressPolicy
{
    /// <inheritdoc />
    public abstract bool IsPublic(IPAddress address);

    /// <inheritdoc />
    public bool IsLocalHost(string host)
    {
        var name = (host ?? string.Empty).Trim().TrimEnd('.').Trim('[', ']').ToLowerInvariant();
        if (name.Length == 0)
        {
            return true;
        }

        if (IPAddress.TryParse(name, out var literal))
        {
            return !IsPublic(literal);
        }

        return name == "localhost" || !name.Contains('.', StringComparison.Ordinal) || name.EndsWith(".localhost", StringComparison.Ordinal)
            || name.EndsWith(".local", StringComparison.Ordinal) || name.EndsWith(".internal", StringComparison.Ordinal)
            || name.EndsWith(".home.arpa", StringComparison.Ordinal);
    }
}
