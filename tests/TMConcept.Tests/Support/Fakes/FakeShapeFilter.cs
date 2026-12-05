using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Shapes;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// A direction filter for list tests that are about something else (plan 0.1.91): every concept and video is shown; <see cref="Tell"/> raises
/// a change. The real filter and the switch are tested in <c>ShapeSwitchTests</c>.
/// </summary>
internal sealed class FakeShapeFilter : IShapeFilter
{
    public event EventHandler? Changed;

    public bool Shows(IConcept concept) => true;

    public bool Shows(VideoRecord video) => true;

    public bool Closes(IConcept concept, bool listed, bool unsaved) => false;

    public void Tell() => Changed?.Invoke(this, EventArgs.Empty);
}
