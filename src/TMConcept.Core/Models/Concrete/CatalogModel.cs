using System.Text.Json.Serialization;

namespace TMConcept.Core.Models;

/// <summary>
/// A model of a provider with its prices (USD per one million tokens unless noted) and limits. Comes from the embedded catalog of its
/// provider (prices dated by <see cref="PricedOn"/>), with prices updated from <see cref="PriceSource"/>. Local models (provider
/// <see cref="ModelProviders.Local"/>) are free and name the components they need (<see cref="Requires"/>).
/// </summary>
public sealed class CatalogModel : ICatalogModel
{
    /// <summary>
    /// Where the model runs, read from <see cref="Provider"/> (S3, B10): decisions use this, never the provider text. Not stored: the catalog
    /// files and the database keep only the provider code.
    /// </summary>
    [JsonIgnore]
    public ModelOrigin Origin => new ProviderCode(Provider).Origin;

    /// <summary>The model runs on this computer or a server of the user (free, no key); not stored.</summary>
    [JsonIgnore]
    public bool RunsHere => new ProviderCode(Provider).RunsHere;

    /// <inheritdoc />
    [JsonIgnore]
    public bool IsLocalOcr => Origin == ModelOrigin.Local && Id == Documents.PageTextEngines.LocalOcrId;

    /// <inheritdoc />
    [JsonIgnore]
    public bool NeedsCard => Origin == ModelOrigin.Local && MinVideoMemoryGb > 0;

    /// <summary>Provider code.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>Model id sent to the provider.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Capabilities.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ModelCapability>))]
    public ModelCapability Capabilities { get; set; }

    /// <summary>Input price.</summary>
    public decimal InputUsd { get; set; }

    /// <summary>Output price (thinking included).</summary>
    public decimal OutputUsd { get; set; }

    /// <summary>Cache read price (0 = same as input).</summary>
    public decimal CacheReadUsd { get; set; }

    /// <summary>Cache write price (0 = same as input).</summary>
    public decimal CacheWriteUsd { get; set; }

    /// <summary>Prompts above this many tokens are billed at the long-context prices (0 = no such tier).</summary>
    public long LongContextTokens { get; set; }

    /// <summary>Long-context input price.</summary>
    public decimal LongInputUsd { get; set; }

    /// <summary>Long-context output price.</summary>
    public decimal LongOutputUsd { get; set; }

    /// <summary>Price of one generated image (image models).</summary>
    public decimal ImageUsd { get; set; }

    /// <summary>Price per one million characters of speech (speech models).</summary>
    public decimal SpeechUsdPerMillionCharacters { get; set; }

    /// <summary>Price of one generated piece of music, whatever its length (music models billed per piece: Lyria).</summary>
    public decimal MusicUsdPerPiece { get; set; }

    /// <summary>Price of one minute of generated music (music models billed by length: ElevenLabs Music).</summary>
    public decimal MusicUsdPerMinute { get; set; }

    /// <summary>
    /// The fixed length of a music model's piece in seconds (Lyria 3 Clip: always 30 s); 0 = the length asked for (or the model's own for a
    /// whole song).
    /// </summary>
    public int MusicSeconds { get; set; }

    /// <summary>
    /// A local music model that sings words the user writes (28 Nov 2026: SongGeneration, YuE): the music page offers a lyrics field for it
    /// when "Instrumental" is off; without words it makes an instrumental piece.
    /// </summary>
    public bool MusicLyrics { get; set; }

    /// <summary>Context window in tokens.</summary>
    public long ContextTokens { get; set; }

    /// <summary>Largest answer in tokens.</summary>
    public int MaxOutputTokens { get; set; }

    /// <summary>Effort levels the model accepts (empty = none).</summary>
    public List<string> Efforts { get; set; } = [];

    /// <summary>Date of the price table (ISO).</summary>
    public string PricedOn { get; set; } = string.Empty;

    /// <summary>Date the provider retires the model (ISO), empty when unknown.</summary>
    public string RetiresOn { get; set; } = string.Empty;

    /// <summary>
    /// The provider's terms for this model beyond its price (plan 0.1.95; a code such as <c>nvidia-trial</c>, empty = nothing beyond the
    /// usual terms): a terms class with this code (<see cref="IModelTerms"/>) says what they mean for the app (whether a person photo may be
    /// sent).
    /// </summary>
    public string Terms { get; set; } = string.Empty;

    /// <summary>
    /// The model is offered free of charge (a free tier or a trial, plan 0.1.95): what is sent may be used by the provider, so a person
    /// photo is not sent to it by default (<see cref="Security.IPersonImageGuard"/>).
    /// </summary>
    public bool FreeTier { get; set; }

    /// <summary>Where the price comes from (<see cref="PriceSources"/>; empty = the built-in table).</summary>
    public string PriceSource { get; set; } = string.Empty;

    /// <summary>Components a local model needs on this computer (installed on save after a confirmation).</summary>
    public List<string> Requires { get; set; } = [];

    /// <summary>
    /// Least graphics card memory (GB) a local model needs to run well (0 = no graphics card needed): its graphics card class
    /// (<see cref="Hardware.VramTiers.ForModel"/>; a card sees its own class and every lower one). A warning, never a block.
    /// </summary>
    public int MinVideoMemoryGb { get; set; }

    /// <summary>Main memory (GB) a local model needs besides (0 = unknown or small); used when its weights move off the graphics card.</summary>
    public int MemoryGb { get; set; }

    /// <summary>
    /// A local model's license code (<c>apache-2.0</c>, <c>flux-non-commercial</c>, <c>cpml</c>, <c>cc-by-nc-4.0</c>…; empty = nothing to say);
    /// the picker names it (<c>license.{code}</c> in the language files).
    /// </summary>
    public string License { get; set; } = string.Empty;

    /// <summary>
    /// What a local model's license allows (<see cref="Models.LicenseUse"/>): anything but commercial use is offered WITH a clear warning and
    /// asked before the first download (0.1.17, the developer), images and voices alike.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter<LicenseUse>))]
    public LicenseUse LicenseUse { get; set; }

    /// <summary>Where the license text is (the model's own page), shown in the license question.</summary>
    public string LicenseUrl { get; set; } = string.Empty;
}
