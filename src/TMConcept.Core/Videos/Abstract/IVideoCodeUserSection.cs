using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// One part of the video code prompt's user text (code layout 2): the video line, the frame line, the language, the look's scene
/// guidance, the scenes and the closing request. The parts come from DI, are written in their <see cref="Order"/> and put one after the
/// other (each ends its own lines); the joined text is the same, byte for byte, as the one method wrote.
/// </summary>
public interface IVideoCodeUserSection
{
    /// <summary>Where the part stands in the user text (lower first).</summary>
    int Order { get; }

    /// <summary>The part's text for the engine's <paramref name="input"/> and the frame's line <paramref name="frame"/> (empty = none); empty = nothing here.</summary>
    string Text(RenderInput input, string frame);
}
