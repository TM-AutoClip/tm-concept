using TMConcept.Core.Models;

namespace TMConcept.Core.Images;

/// <summary>The read side of <see cref="ImageRequest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IImageRequest
{
    /// <summary>See <see cref="ImageRequest.Prompt"/>.</summary>
    string Prompt { get; }

    /// <summary>See <see cref="ImageRequest.Width"/>.</summary>
    int Width { get; }

    /// <summary>See <see cref="ImageRequest.Height"/>.</summary>
    int Height { get; }

    /// <summary>See <see cref="ImageRequest.Output"/>.</summary>
    string Output { get; }

    /// <summary>See <see cref="ImageRequest.Model"/>.</summary>
    ResolvedModel Model { get; }

    /// <summary>
    /// What the picture must not show (null = the model's own default). Only models guided with a scale above 1 read it (Stable Diffusion
    /// 3.5, Qwen-Image); the distilled ones (FLUX klein, Z-Image Turbo, SDXL Lightning) ignore it.
    /// </summary>
    string? NegativePrompt { get; }
}
