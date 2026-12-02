namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="ClosingLanguage"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IClosingLanguage
{
    /// <summary>Language code (<see cref="Profiles.ContentLanguages"/>).</summary>
    string Code { get; }

    /// <summary>End card button with "subscribe" ("Abone ol").</summary>
    string SubscribeLabel { get; }

    /// <summary>End card button with "follow" ("Takip et").</summary>
    string FollowLabel { get; }

    /// <summary>One line per <see cref="ClosingPhrase"/>.</summary>
    IReadOnlyList<ClosingLine> Lines { get; }
}
