namespace TMConcept.Core.Settings;

/// <summary>
/// The keys of the terms the user accepts once that are not a model's own licence (S3, B11): they sit in
/// <see cref="AppSettings.AcceptedLicenses"/> next to the models' keys (<c>provider/id</c>). A key is never renamed: it is what the user agreed to.
/// </summary>
public static class LicenseTermKeys
{
    /// <summary>The Remotion licence (Remotion is source-available, not open source).</summary>
    public const string Remotion = "terms/remotion";

    /// <summary>The use restrictions of the Supertonic 3 voice (OpenRAIL-M).</summary>
    public const string Supertonic = "terms/supertonic";

    /// <summary>NVIDIA's API trial terms (plan 0.1.96), asked once before the first model under them runs.</summary>
    public const string Nvidia = "terms/nvidia";
}
