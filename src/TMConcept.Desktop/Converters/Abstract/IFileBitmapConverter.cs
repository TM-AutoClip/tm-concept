using Avalonia.Data.Converters;

namespace TMConcept.Desktop.Converters;

/// <summary>
/// Turns a picture file's path into a bitmap for an image control (code layout 4, 0.1.87: the converter is bound to an interface of ours; the
/// views use its one shared instance).
/// </summary>
public interface IFileBitmapConverter : IValueConverter
{
}
