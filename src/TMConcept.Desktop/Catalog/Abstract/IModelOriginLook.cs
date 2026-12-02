namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="ModelOriginLook"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IModelOriginLook
{
    /// <summary>See <see cref="ModelOriginLook.WhereKey"/>.</summary>
    string WhereKey { get; }

    /// <summary>See <see cref="ModelOriginLook.FreeKey"/>.</summary>
    string? FreeKey { get; }

    /// <summary>See <see cref="ModelOriginLook.ShowsCardClass"/>.</summary>
    bool ShowsCardClass { get; }

    /// <summary>See <see cref="ModelOriginLook.InstallPrefix"/>.</summary>
    string? InstallPrefix { get; }

    /// <summary>See <see cref="ModelOriginLook.UnavailableKey"/>.</summary>
    string? UnavailableKey { get; }
}
