namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="AccountVoice"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAccountVoice
{
    /// <summary>See <see cref="AccountVoice.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="AccountVoice.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="AccountVoice.Category"/>.</summary>
    string Category { get; }

    /// <summary>See <see cref="AccountVoice.Languages"/>.</summary>
    IReadOnlyList<string> Languages { get; }
}
