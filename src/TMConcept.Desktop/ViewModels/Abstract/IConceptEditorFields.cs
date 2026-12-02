namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The editor of the concept detail panel (big classes 2: a part of <see cref="ConceptDetailViewModel"/>): the title, summary and text being
/// edited with their limits and the placeholders of the drop-down, the lines under them (why it was not saved, a look-alike, an AI result
/// ready), and whether something typed would be lost (an AI result always counts).
/// </summary>
public interface IConceptEditorFields : IViewModel
{
    /// <summary>The title in the editor.</summary>
    string EditHeadline { get; set; }

    /// <summary>The summary in the editor.</summary>
    string EditSummary { get; set; }

    /// <summary>The text in the editor.</summary>
    string EditText { get; set; }

    /// <summary>Why the text was not saved (red).</summary>
    string EditStatus { get; set; }

    /// <summary>A warning in the editor (yellow): the new title looks like another concept.</summary>
    string EditNotice { get; }

    /// <summary>A plain line in the editor: an AI result is ready (with its cost).</summary>
    string EditInfo { get; }

    /// <summary>Longest title.</summary>
    int EditHeadlineMax { get; }

    /// <summary>Longest summary.</summary>
    int EditSummaryMax { get; }

    /// <summary>Longest concept text.</summary>
    int EditMax { get; }

    /// <summary>The placeholders of the editor's drop-down.</summary>
    IReadOnlyList<MarkerOption> Placeholders { get; }

    /// <summary>The editor holds an AI result (not saved yet).</summary>
    bool FromAi { get; }

    /// <summary>Whether something typed would be lost: an AI result, or a title, summary or text other than the one opened.</summary>
    bool Changed { get; }

    /// <summary>Opens the editor with these texts and lines (<paramref name="fromAi"/>: an AI result).</summary>
    void Open(string title, string summary, string content, string info, string notice, bool fromAi);

    /// <summary>Clears the editor's lines (its texts stay until the next open).</summary>
    void Close();
}
