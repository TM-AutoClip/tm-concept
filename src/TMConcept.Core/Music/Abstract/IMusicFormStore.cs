namespace TMConcept.Core.Music;

/// <summary>
/// The Müzik üret page's last form (music 2, 3 Dec 2026): one settings document (no schema step; it travels with the settings part of a
/// backup), written when a piece is made and read when the page opens.
/// </summary>
public interface IMusicFormStore
{
    /// <summary>The last form; null when none was kept.</summary>
    Task<IMusicPromptForm?> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Keeps <paramref name="form"/> as the last form.</summary>
    Task SaveAsync(IMusicPromptForm form, CancellationToken cancellationToken);
}
