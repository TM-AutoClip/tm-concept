namespace TMConcept.Core.Chat;

/// <summary>
/// An image sent to a vision model, with what it shows (<see cref="ImageRole"/>; no default, so every place that makes one says it: the
/// person image guard decides on it, plan 0.1.95).
/// </summary>
public sealed record ImagePart(byte[] Data, string MimeType, ImageRole Role) : IImagePart;
