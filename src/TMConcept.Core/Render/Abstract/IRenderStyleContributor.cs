using TMConcept.Core.Styles;

namespace TMConcept.Core.Render;

/// <summary>
/// One layer a video's settings add to its render input after the style tokens (S6 of the code layout report, B20; before, the style builder
/// called each layer's static builder by name): the finishing layer, the pixel layer. The layers come from DI and run by their
/// <see cref="Order"/>; a new layer the app draws (an effect, a transition kit) is a new contributor.
/// </summary>
public interface IRenderStyleContributor
{
    /// <summary>Where the layer runs among the others (lower first).</summary>
    int Order { get; }

    /// <summary>Adds the layer of <paramref name="settings"/> to <paramref name="input"/> (its <see cref="RenderInput.Style"/> is already set).</summary>
    void Contribute(RenderInput input, IVideoSettings settings);
}
