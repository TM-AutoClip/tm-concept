namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="SavedPalette"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ISavedPalette
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Name (at most <see cref="VideoStyleLimits.NameMax"/> characters).</summary>
    string Name { get; }

    /// <summary>The colours (its id is <see cref="VideoPalettes.CustomId"/>).</summary>
    VideoPalette Colors { get; }

    /// <summary>Created (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }
}
