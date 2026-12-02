using Avalonia.Media;
using TMConcept.Core.Styles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="FontOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IFontOption
{
    /// <summary>See <see cref="FontOption.Font"/>.</summary>
    VideoFont Font { get; }

    /// <summary>See <see cref="FontOption.Preview"/>.</summary>
    FontFamily Preview { get; }
}
