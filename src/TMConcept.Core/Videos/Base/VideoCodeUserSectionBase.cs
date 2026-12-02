using System.Globalization;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The common part of the video code prompt's user parts: numbers are written the same in every culture, a text from the user is one line
/// in « » quotes (its own quotes turned into plain ones), a missing input is a contract break.
/// </summary>
public abstract class VideoCodeUserSectionBase : IVideoCodeUserSection
{
    /// <summary>Numbers in the prompt are written the same in every culture.</summary>
    protected static CultureInfo C => CultureInfo.InvariantCulture;

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public string Text(RenderInput input, string frame)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(frame);
        return Write(input, frame);
    }

    /// <summary>The part's own text.</summary>
    protected abstract string Write(RenderInput input, string frame);

    /// <summary>A text from the concept as one line for « » quotes.</summary>
    protected static string Clean(string text) =>
        Core.Text.TextClean.OneLine(text, 600).Replace("«", "\"", StringComparison.Ordinal).Replace("»", "\"", StringComparison.Ordinal);
}
