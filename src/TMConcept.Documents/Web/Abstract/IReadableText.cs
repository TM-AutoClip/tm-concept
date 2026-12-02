namespace TMConcept.Documents.Web;

/// <summary>The readable text of a web page as Markdown, without running anything, and the text of a page's bytes in its charset.</summary>
public interface IReadableText
{
    /// <summary>The title and the Markdown text of a page's HTML.</summary>
    (string Title, string Text) FromHtml(string html);

    /// <summary>The charset a page declares in a meta tag; empty when none.</summary>
    string DeclaredCharset(string head);

    /// <summary>The text of a page's bytes in a charset (from the header, else the page's meta tag, else UTF-8).</summary>
    string Decode(byte[] body, string charset);
}
