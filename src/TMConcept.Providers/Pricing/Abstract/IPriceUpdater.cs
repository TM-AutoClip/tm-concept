namespace TMConcept.Providers.Pricing;

/// <summary>Keeps the online models' prices current: the saved ones at the start, a download at most once a day.</summary>
public interface IPriceUpdater
{
    /// <summary>The folder of the saved prices.</summary>
    string Folder { get; }

    /// <summary>Applies the saved prices to the catalog.</summary>
    void LoadSaved();

    /// <summary>Downloads the prices when due (or when <paramref name="force"/>); true when new prices were applied.</summary>
    Task<bool> UpdateAsync(bool force, CancellationToken cancellationToken);
}
