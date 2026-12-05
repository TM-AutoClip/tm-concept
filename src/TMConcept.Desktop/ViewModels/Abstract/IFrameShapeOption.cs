using System.Windows.Input;
using TMConcept.Core.Profiles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>One button of the "Dikey | Yatay" switch (plan 0.1.91): a picture shape of the catalog, never a name the page knows.</summary>
public interface IFrameShapeOption : IViewModel
{
    /// <summary>The direction the button chooses.</summary>
    VideoFormat Format { get; }

    /// <summary>The button's word ("Dikey", "Yatay") in the interface language.</summary>
    string Label { get; }

    /// <summary>Whether it is the profile's chosen direction.</summary>
    bool IsSelected { get; }

    /// <summary>Chooses this direction.</summary>
    ICommand SelectCommand { get; }
}
