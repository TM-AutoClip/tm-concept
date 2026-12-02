namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="ModelFacts"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IModelFacts
{
    /// <summary>See <see cref="ModelFacts.Languages"/>.</summary>
    IReadOnlyList<string>? Languages { get; }

    /// <summary>See <see cref="ModelFacts.CopiesVoice"/>.</summary>
    bool? CopiesVoice { get; }

    /// <summary>See <see cref="ModelFacts.DownloadBytes"/>.</summary>
    long? DownloadBytes { get; }

    /// <summary>See <see cref="ModelFacts.CardBytes"/>.</summary>
    long? CardBytes { get; }

    /// <summary>See <see cref="ModelFacts.NoCard"/>.</summary>
    bool NoCard { get; }

    /// <summary>See <see cref="ModelFacts.ProcessorChosen"/>.</summary>
    bool ProcessorChosen { get; }

    /// <summary>See <see cref="ModelFacts.ProviderName"/>.</summary>
    string? ProviderName { get; }

    /// <summary>See <see cref="ModelFacts.TrainedContextTokens"/>.</summary>
    long TrainedContextTokens { get; }

    /// <summary>See <see cref="ModelFacts.CanThink"/>.</summary>
    bool? CanThink { get; }
}
