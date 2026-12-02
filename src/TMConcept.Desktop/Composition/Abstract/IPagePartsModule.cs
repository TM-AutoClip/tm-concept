using Microsoft.Extensions.DependencyInjection;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// Registers the parts the other large pages hand their work to (big classes 2: the document library and section, the concept page and its
/// detail panel, the produced videos, the profile, Settings → General and "Kanaldan esinlen"); one module instead of more lines in the app's
/// container list.
/// </summary>
public interface IPagePartsModule
{
    /// <summary>Adds the pages' parts to <paramref name="services"/>.</summary>
    void Register(IServiceCollection services);
}
