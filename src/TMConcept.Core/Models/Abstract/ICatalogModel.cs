using System.Text.Json.Serialization;

namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="CatalogModel"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ICatalogModel
{
    /// <summary>Where the model runs, read from <see cref="Provider"/>: decisions use this, never the provider text.</summary>
    ModelOrigin Origin { get; }

    /// <summary>
    /// Whether this is the app's local OCR engine (a catalog model of the <c>local</c> provider that reads text only: never offered to
    /// describe an image; 0.1.88: was PageTextEngines.IsLocalOcr, the model's own fact like <see cref="Origin"/>).
    /// </summary>
    bool IsLocalOcr { get; }

    /// <summary>
    /// Whether this is a local model made for an (NVIDIA) graphics card: its catalog entry names a card class (0.1.88: was
    /// LocalMusicSupport.NeedsCard, the model's own fact).
    /// </summary>
    bool NeedsCard { get; }

    /// <summary>The model runs on this computer or a server of the user (free, no key).</summary>
    bool RunsHere { get; }

    /// <summary>Provider code.</summary>
    string Provider { get; }

    /// <summary>Model id sent to the provider.</summary>
    string Id { get; }

    /// <summary>Display name.</summary>
    string Name { get; }

    /// <summary>Capabilities.</summary>
    ModelCapability Capabilities { get; }

    /// <summary>Input price.</summary>
    decimal InputUsd { get; }

    /// <summary>Output price (thinking included).</summary>
    decimal OutputUsd { get; }

    /// <summary>Cache read price (0 = same as input).</summary>
    decimal CacheReadUsd { get; }

    /// <summary>Cache write price (0 = same as input).</summary>
    decimal CacheWriteUsd { get; }

    /// <summary>Prompts above this many tokens are billed at the long-context prices (0 = no such tier).</summary>
    long LongContextTokens { get; }

    /// <summary>Long-context input price.</summary>
    decimal LongInputUsd { get; }

    /// <summary>Long-context output price.</summary>
    decimal LongOutputUsd { get; }

    /// <summary>Price of one generated image (image models).</summary>
    decimal ImageUsd { get; }

    /// <summary>Price per one million characters of speech (speech models).</summary>
    decimal SpeechUsdPerMillionCharacters { get; }

    /// <summary>Price of one generated piece of music, whatever its length (music models billed per piece: Lyria).</summary>
    decimal MusicUsdPerPiece { get; }

    /// <summary>Price of one minute of generated music (music models billed by length: ElevenLabs Music).</summary>
    decimal MusicUsdPerMinute { get; }

    /// <summary>
    /// The fixed length of a music model's piece in seconds (Lyria 3 Clip: always 30 s); 0 = the length asked for (or the model's own for a
    /// whole song).
    /// </summary>
    int MusicSeconds { get; }

    /// <summary>
    /// A local music model that sings words the user writes (28 Nov 2026: SongGeneration, YuE): the music page offers a lyrics field for it
    /// when "Instrumental" is off; without words it makes an instrumental piece.
    /// </summary>
    bool MusicLyrics { get; }

    /// <summary>Context window in tokens.</summary>
    long ContextTokens { get; }

    /// <summary>Largest answer in tokens.</summary>
    int MaxOutputTokens { get; }

    /// <summary>Effort levels the model accepts (empty = none).</summary>
    List<string> Efforts { get; }

    /// <summary>Date of the price table (ISO).</summary>
    string PricedOn { get; }

    /// <summary>Date the provider retires the model (ISO), empty when unknown.</summary>
    string RetiresOn { get; }

    /// <summary>See <see cref="CatalogModel.Terms"/>.</summary>
    string Terms { get; }

    /// <summary>See <see cref="CatalogModel.FreeTier"/>.</summary>
    bool FreeTier { get; }

    /// <summary>Where the price comes from (<see cref="PriceSources"/>; empty = the built-in table).</summary>
    string PriceSource { get; }

    /// <summary>Components a local model needs on this computer (installed on save after a confirmation).</summary>
    List<string> Requires { get; }

    /// <summary>
    /// Least graphics card memory (GB) a local model needs to run well (0 = no graphics card needed): its graphics card class
    /// (<see cref="Hardware.VramTiers.ForModel"/>; a card sees its own class and every lower one). A warning, never a block.
    /// </summary>
    int MinVideoMemoryGb { get; }

    /// <summary>Main memory (GB) a local model needs besides (0 = unknown or small); used when its weights move off the graphics card.</summary>
    int MemoryGb { get; }

    /// <summary>
    /// A local model's license code (<c>apache-2.0</c>, <c>flux-non-commercial</c>, <c>cpml</c>, <c>cc-by-nc-4.0</c>…; empty = nothing to say);
    /// the picker names it (<c>license.{code}</c> in the language files).
    /// </summary>
    string License { get; }

    /// <summary>
    /// What a local model's license allows (<see cref="Models.LicenseUse"/>): anything but commercial use is offered WITH a clear warning and
    /// asked before the first download (0.1.17, the developer), images and voices alike.
    /// </summary>
    LicenseUse LicenseUse { get; }

    /// <summary>Where the license text is (the model's own page), shown in the license question.</summary>
    string LicenseUrl { get; }
}
