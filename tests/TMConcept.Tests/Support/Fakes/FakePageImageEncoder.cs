using TMConcept.Core.Chat;
using TMConcept.Documents.Pdf;

namespace TMConcept.Tests.Fakes;

/// <summary>"Encodes" a drawn page as a few bytes marked as a JPEG.</summary>
internal sealed class FakePageImageEncoder : IPageImageEncoder
{
    public ImagePart Encode(RenderedPage page) => new([0xFF, 0xD8, 0xFF, (byte)page.Width, (byte)page.Height], "image/jpeg", ImageRole.Page);
}
