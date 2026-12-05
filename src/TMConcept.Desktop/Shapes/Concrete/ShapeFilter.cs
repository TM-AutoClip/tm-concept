using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.Shapes;

/// <summary>The app's <see cref="IShapeFilter"/>: the selected profile (<see cref="ICurrentProfile"/>) and its choice (<see cref="IShapeSelection"/>).</summary>
public sealed class ShapeFilter : IShapeFilter
{
    private readonly ICurrentProfile _session;
    private readonly IShapeSelection _selection;

    /// <summary>Follows the selection of the selected profile (another profile's change is not told).</summary>
    public ShapeFilter(ICurrentProfile session, IShapeSelection selection)
    {
        _session = session;
        _selection = selection;
        selection.Changed += (_, change) =>
        {
            if (change.ProfileId == _session.Profile?.Id)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool Shows(IConcept concept) => _session.Profile is { } profile && _selection.Shows(profile, concept);

    /// <inheritdoc />
    public bool Shows(VideoRecord video) => _session.Profile is { } profile && _selection.Shows(profile, video);

    /// <inheritdoc />
    public bool Closes(IConcept concept, bool listed, bool unsaved) => !Shows(concept) && !listed && !unsaved;
}
