using System.Text;

namespace TMConcept.Core.Subtitles;

/// <summary>The contract of <see cref="AlignmentText"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IAlignmentText
{
    /// <summary>The compared form of one word (empty when it has no letter or digit: "—", "…").</summary>
    string Fold(string word);
}
