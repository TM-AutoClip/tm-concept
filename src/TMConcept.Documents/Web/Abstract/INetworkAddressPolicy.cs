using System.Net;

namespace TMConcept.Documents.Web;

/// <summary>
/// Which addresses a document or a research request may reach (0.1.83: a service, before a static class): only the public internet, never
/// this computer, the local network or the cloud metadata address. Checked on the typed host and again on every address a name resolves to.
/// </summary>
public interface INetworkAddressPolicy
{
    /// <summary>Whether <paramref name="address"/> is on the public internet.</summary>
    bool IsPublic(IPAddress address);

    /// <summary>Whether <paramref name="host"/> names this computer or the local network (an empty host counts as local).</summary>
    bool IsLocalHost(string host);
}
