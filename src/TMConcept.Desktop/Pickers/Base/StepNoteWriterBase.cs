using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Pickers;

/// <summary>
/// The frame of a card's note (<see cref="IStepNoteWriter"/>): the colours are cleared, nothing chosen / an unavailable model / an off step
/// have their fixed note, a model's parts come from the subclass, the replaced choice's reason stands first, and one colour wins.
/// </summary>
public abstract class StepNoteWriterBase(IAppText text) : IStepNoteWriter
{
    /// <summary>The app's texts.</summary>
    protected IAppText Text => text;

    /// <inheritdoc />
    public async Task WriteAsync(StepModelRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        row.NoteIsWarning = false;
        row.NoteIsCaution = false;
        row.NoteIsError = false;
        row.NoteIsOk = false;
        var selected = row.Selected;
        if (selected is null)
        {
            row.Note = string.Empty;
            return;
        }

        if (selected.Kind == StepOptionKind.Unavailable)
        {
            row.Note = row.Unavailable;
            row.NoteIsError = true;
            return;
        }

        if (selected.Model is not { } model)
        {
            row.Note = row.Step.Optional ? text["step." + row.Step.Code + ".off.note"] : string.Empty;
            row.NoteIsWarning = row.IsVoiceStep;
            return;
        }

        var parts = await PartsAsync(row, model).ConfigureAwait(true);
        if (row.Fallback.Length > 0)
        {
            parts.Insert(0, row.Fallback);
            row.NoteIsWarning = true;
        }

        row.Note = string.Join(" ", parts);

        // One colour for the whole note: red wins over orange, orange over yellow, yellow over green.
        row.NoteIsCaution &= !row.NoteIsError;
        row.NoteIsWarning &= !row.NoteIsError && !row.NoteIsCaution;
        row.NoteIsOk &= !row.NoteIsError && !row.NoteIsCaution && !row.NoteIsWarning;
    }

    /// <summary>The parts of the note of a chosen model; the parts set the row's colour flags they need.</summary>
    protected abstract Task<List<string>> PartsAsync(StepModelRowViewModel row, CatalogModel model);
}
