namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="FocusCatalogFile"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IFocusCatalogFile
{
    /// <summary>The drop-downs.</summary>
    List<FocusDimension> Dimensions { get; }
}
