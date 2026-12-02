namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="UpdateOffer"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IUpdateOffer
{
    /// <summary>See <see cref="UpdateOffer.Version"/>.</summary>
    AppVersion Version { get; }

    /// <summary>See <see cref="UpdateOffer.Current"/>.</summary>
    string Current { get; }

    /// <summary>See <see cref="UpdateOffer.Notes"/>.</summary>
    string Notes { get; }

    /// <summary>See <see cref="UpdateOffer.Page"/>.</summary>
    Uri Page { get; }

    /// <summary>See <see cref="UpdateOffer.Asset"/>.</summary>
    GitHubAsset? Asset { get; }

    /// <summary>See <see cref="UpdateOffer.Sha256"/>.</summary>
    string? Sha256 { get; }

    /// <summary>See <see cref="UpdateOffer.Problem"/>.</summary>
    string Problem { get; }

    /// <summary>See <see cref="UpdateOffer.Versions"/>.</summary>
    IReadOnlyList<VersionNotes> Versions { get; }

    /// <summary>See <see cref="UpdateOffer.Installed"/>.</summary>
    InstalledUpdate? Installed { get; }

    /// <summary>See <see cref="UpdateOffer.CanInstall"/>.</summary>
    bool CanInstall { get; }
}
