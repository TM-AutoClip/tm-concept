namespace TMConcept.Documents.Ocr;

/// <summary>The recogniser's character list (CTC classes).</summary>
public interface IOcrDictionary
{
    /// <summary>The characters, in class order.</summary>
    IReadOnlyList<string> Characters { get; }

    /// <summary>The number of classes (with the blank and the space).</summary>
    int Classes { get; }

    /// <summary>The class of a character (0 = not in the list).</summary>
    int Class(string character);

    /// <summary>The text of a class (empty for the blank or a class outside the list).</summary>
    string Text(int index);
}
