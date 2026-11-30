namespace TMConcept.Core.ContentKinds;

/// <summary>
/// The stored ids of the content kinds (<see cref="Profiles.Profile.ContentKind"/>; an id is kept, never a shown name). A new kind is a new id,
/// a new class and its fragment files (<c>ContentKinds/Files/&lt;lang&gt;/&lt;id&gt;.txt</c>).
/// </summary>
public static class ContentKindIds
{
    /// <summary>None chosen: the model takes the kind from the channel content (every profile made before 0.1.72).</summary>
    public const string Inferred = "";

    /// <summary>History.</summary>
    public const string History = "history";

    /// <summary>Science.</summary>
    public const string Science = "science";

    /// <summary>Technology.</summary>
    public const string Technology = "technology";

    /// <summary>Nature and animals.</summary>
    public const string Nature = "nature";

    /// <summary>A person's life.</summary>
    public const string Biography = "biography";

    /// <summary>Mysteries and unsolved cases.</summary>
    public const string Mystery = "mystery";

    /// <summary>Ranked lists ("7 …").</summary>
    public const string List = "list";

    /// <summary>Commentary on current events.</summary>
    public const string Commentary = "commentary";
}
