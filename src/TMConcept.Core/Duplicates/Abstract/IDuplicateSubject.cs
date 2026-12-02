namespace TMConcept.Core.Duplicates;

/// <summary>The read side of <see cref="DuplicateSubject"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDuplicateSubject
{
    /// <summary>See <see cref="DuplicateSubject.Id"/>.</summary>
    Guid Id { get; }

    /// <summary>See <see cref="DuplicateSubject.Number"/>.</summary>
    int Number { get; }

    /// <summary>See <see cref="DuplicateSubject.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="DuplicateSubject.Summary"/>.</summary>
    string Summary { get; }
}
