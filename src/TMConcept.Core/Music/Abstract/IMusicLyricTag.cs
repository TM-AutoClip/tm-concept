namespace TMConcept.Core.Music;

/// <summary>
/// A tag a music model's words understand (music 2, 3 Dec 2026): the app's own key of the tag (its names on screen are the text
/// <c>music.ltag.&lt;key&gt;</c>, several separated by <c>|</c>: "nakarat|koro") and what the model gets (<c>[Chorus]</c>,
/// <c>[chorus]</c>, <c>[powerful belting]</c>), from the model's official documentation. Declared in the model's own class.
/// </summary>
public interface IMusicLyricTag
{
    /// <summary>The app's key of the tag (<c>chorus</c>, <c>building-energy</c>).</summary>
    string Key { get; }

    /// <summary>What the model gets, with its brackets (<c>[Chorus]</c>).</summary>
    string Written { get; }

    /// <summary>The written tag without its brackets (<c>Chorus</c>).</summary>
    string Inner { get; }
}
