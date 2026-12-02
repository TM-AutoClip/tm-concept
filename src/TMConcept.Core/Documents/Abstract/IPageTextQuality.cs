using System.Globalization;
using System.Text;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="PageTextQuality"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IPageTextQuality
{
    /// <summary>Whether <paramref name="text"/> is a usable text layer.</summary>
    bool Usable(string? text);
}
