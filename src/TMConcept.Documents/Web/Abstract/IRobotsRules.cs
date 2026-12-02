namespace TMConcept.Documents.Web;

/// <summary>A site's robots.txt rules for the app's product token.</summary>
public interface IRobotsRules
{
    /// <summary>Whether the rules allow fetching <paramref name="address"/>.</summary>
    bool Allows(Uri address);
}
