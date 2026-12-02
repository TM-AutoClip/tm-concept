namespace TMConcept.Core.Chat;

/// <summary>The read side of <see cref="ChatUsage"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IChatUsage
{
    /// <summary>See <see cref="ChatUsage.Input"/>.</summary>
    long Input { get; }

    /// <summary>See <see cref="ChatUsage.CacheRead"/>.</summary>
    long CacheRead { get; }

    /// <summary>See <see cref="ChatUsage.CacheWrite"/>.</summary>
    long CacheWrite { get; }

    /// <summary>See <see cref="ChatUsage.Output"/>.</summary>
    long Output { get; }

    /// <summary>The prompt size (all input kinds).</summary>
    long Prompt { get; }
}
