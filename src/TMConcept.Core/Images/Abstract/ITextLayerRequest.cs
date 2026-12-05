namespace TMConcept.Core.Images;

/// <summary>The read side of <see cref="TextLayerRequest"/> (code layout: every record is bound to a contract of its own).</summary>
public interface ITextLayerRequest
{
    /// <summary>See <see cref="TextLayerRequest.Background"/>.</summary>
    string Background { get; }

    /// <summary>See <see cref="TextLayerRequest.Output"/>.</summary>
    string Output { get; }

    /// <summary>See <see cref="TextLayerRequest.Width"/>.</summary>
    int Width { get; }

    /// <summary>See <see cref="TextLayerRequest.Height"/>.</summary>
    int Height { get; }

    /// <summary>See <see cref="TextLayerRequest.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="TextLayerRequest.Zone"/>.</summary>
    TextZone Zone { get; }

    /// <summary>See <see cref="TextLayerRequest.Language"/>.</summary>
    string Language { get; }
}
