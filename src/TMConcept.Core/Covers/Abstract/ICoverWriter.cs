using TMConcept.Core.Models;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// Writes a cover's words and its picture's prompt (plan 0.1.93) from the concept's title, its topic and the narration: the hook, the image
/// prompt (ending with "no text"), the band of the hook and the band of the subject. What it pays goes to <paramref name="steps"/>.
/// </summary>
public interface ICoverWriter
{
    /// <summary>The checked cover text; <see cref="CoverException"/> when the answer stays unusable after one repair.</summary>
    Task<CoverText> WriteAsync(CoverBrief brief, ResolvedModel model, IVideoStepProgress steps, CancellationToken cancellationToken);
}
