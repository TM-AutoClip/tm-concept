using System.Buffers.Binary;
using System.IO.Compression;

namespace TMConcept.Core.Videos;

/// <summary>
/// The stand-in picture of a scene in the plan preview (code layout 2: a service from DI, it writes a file; was a static class).
/// </summary>
public interface IPlaceholderImage
{
    /// <summary>Writes a <paramref name="width"/> × <paramref name="height"/> placeholder to <paramref name="file"/>.</summary>
    Task WriteAsync(string file, int width, int height, CancellationToken cancellationToken);

    /// <summary>The PNG bytes (8-bit grey; every row filtered with "none").</summary>
    byte[] Png(int width, int height);
}
