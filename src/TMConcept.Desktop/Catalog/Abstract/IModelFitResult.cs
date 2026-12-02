namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="ModelFitResult"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IModelFitResult
{
    /// <summary>See <see cref="ModelFitResult.Verdict"/>.</summary>
    ModelFitVerdict Verdict { get; }

    /// <summary>See <see cref="ModelFitResult.Note"/>.</summary>
    string Note { get; }

    /// <summary>See <see cref="ModelFitResult.Card"/>.</summary>
    long? Card { get; }

    /// <summary>See <see cref="ModelFitResult.NoCard"/>.</summary>
    bool NoCard { get; }

    /// <summary>See <see cref="ModelFitResult.ProcessorChosen"/>.</summary>
    bool ProcessorChosen { get; }
}
