using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Shapes;

/// <summary>
/// What the lists of the pages show of the selected profile (plan 0.1.91): the concepts and made videos of the direction chosen on the
/// "Dikey | Yatay" switch. One place for the pages' lists (the Concepts page, the video page's approved and made lists, the Produced page),
/// so none of them reads the profile or the selection itself; the lists are filtered in memory.
/// </summary>
public interface IShapeFilter
{
    /// <summary>The selected profile's direction changed: a list shows what it read again through this filter (nothing is read again).</summary>
    event EventHandler? Changed;

    /// <summary>Whether <paramref name="concept"/> belongs to the chosen direction; nothing is shown without a selected profile.</summary>
    bool Shows(IConcept concept);

    /// <summary>Whether the made <paramref name="video"/> belongs to the chosen direction; nothing is shown without a selected profile.</summary>
    bool Shows(VideoRecord video);

    /// <summary>
    /// One rule for every page with the concept panel (plan 0.1.91 review), after another direction was chosen: whether the panel's open
    /// <paramref name="concept"/> closes. It closes when its direction is no longer shown, the page does not list it any more
    /// (<paramref name="listed"/>; the video queue keeps every direction) and it holds no unsaved work (<paramref name="unsaved"/> stays open
    /// until it is saved or left).
    /// </summary>
    bool Closes(IConcept concept, bool listed, bool unsaved);
}
