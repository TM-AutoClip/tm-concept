using System.Text;

namespace TMConcept.Core.Text;

/// <summary>The contract of <see cref="TurkishHarmony"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface ITurkishHarmony
{
    /// <summary>The suffix agreed with <paramref name="stem"/> (in lower case).</summary>
    string Suffix(string stem, string suffix);

    /// <summary>The stem with the agreed suffix joined to it (no apostrophe): "Gugıl" + "'ın" → "Gugılın", "dört" + "ü" → "dördü".</summary>
    string Attach(string stem, string suffix);
}
