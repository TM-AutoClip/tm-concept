namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="AppModelGroup"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IAppModelGroup
{
    /// <summary>See <see cref="AppModelGroup.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="AppModelGroup.IsYourCard"/>.</summary>
    bool IsYourCard { get; }

    /// <summary>See <see cref="AppModelGroup.Rows"/>.</summary>
    IReadOnlyList<AppModelRowViewModel> Rows { get; }
}
