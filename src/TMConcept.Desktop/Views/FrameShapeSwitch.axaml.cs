namespace TMConcept.Desktop.Views;

/// <summary>
/// The "Dikey | Yatay" switch on top of the Concepts, Concept → video and Produced pages (plan 0.1.91): one segment per picture shape of the
/// catalog (<see cref="ViewModels.IFrameShapeSwitchViewModel"/>), the profile's chosen direction checked.
/// </summary>
public sealed partial class FrameShapeSwitch : ViewBase
{
    /// <summary>Creates.</summary>
    public FrameShapeSwitch() => InitializeComponent();
}
