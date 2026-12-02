using System.Text;

namespace TMConcept.Documents.Web;

/// <summary>The charset part of reading a page: the header's charset, else the one the page declares, else UTF-8; the HTML is the subclass's.</summary>
public abstract class ReadableTextBase : IReadableText
{
    /// <inheritdoc />
    public abstract (string Title, string Text) FromHtml(string html);

    /// <inheritdoc />
    public abstract string DeclaredCharset(string head);

    /// <inheritdoc />
    public string Decode(byte[] body, string charset)
    {
        ArgumentNullException.ThrowIfNull(body);
        var name = charset;
        if (name.Length == 0)
        {
            name = DeclaredCharset(Encoding.ASCII.GetString(body, 0, Math.Min(body.Length, 4096)));
        }

        // The old code pages too (windows-1254 and iso-8859-9 of older Turkish pages); an unknown name is read as UTF-8.
        var encoding = name.Length > 0 ? Extractors.LegacyEncodings.Named(name) ?? Encoding.UTF8 : Encoding.UTF8;
        return encoding.GetString(body);
    }
}
