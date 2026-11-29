using TMConcept.Core.Engines;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>The "Template" block of the video code prompt (S1, 28 Nov 2026: a DI service).</summary>
public interface IVideoStylePrompt
{
    /// <summary>The block for <paramref name="style"/> on <paramref name="engine"/> in the video's <paramref name="language"/>.</summary>
    string Block(IEngineDialect engine, IVideoSettings style, string language);
}
