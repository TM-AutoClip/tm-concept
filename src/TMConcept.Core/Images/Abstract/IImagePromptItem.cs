namespace TMConcept.Core.Images;

/// <summary>The read side of <see cref="ImagePromptItem"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IImagePromptItem
{
    /// <summary>See <see cref="ImagePromptItem.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="ImagePromptItem.Prompt"/>.</summary>
    string Prompt { get; }
}
