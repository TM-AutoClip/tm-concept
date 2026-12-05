namespace TMConcept.Desktop.Guides;

/// <summary>
/// The shared body of a step-by-step guide (plan 0.1.98): a subclass names its provider and title and lists its steps and notes once; the
/// lists are built once and read many times.
/// </summary>
public abstract class GuideStepsBase : IGuideSteps
{
    private IReadOnlyList<IGuideStep>? _steps;
    private IReadOnlyList<string>? _notes;

    /// <inheritdoc />
    public abstract string Provider { get; }

    /// <inheritdoc />
    public abstract string TitleKey { get; }

    /// <inheritdoc />
    public IReadOnlyList<IGuideStep> Steps => _steps ??= [.. Define()];

    /// <inheritdoc />
    public IReadOnlyList<string> NoteKeys => _notes ??= [.. Notes()];

    /// <summary>The steps in order.</summary>
    protected abstract IEnumerable<IGuideStep> Define();

    /// <summary>The note lines (none unless a guide has some).</summary>
    protected virtual IEnumerable<string> Notes() => [];
}
