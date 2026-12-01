namespace TMConcept.Core.Diagnostics;

/// <summary>
/// How much of the user's text an error line may carry (0.1.77, plan "gece-plani-1-aralik-concept": "metin evet, medya hayır"): when a voice
/// or whisper.cpp fails on a scene, the scene's narration text, masked and cut to <see cref="NarrationMaxBytes"/>; the sound, a picture or a
/// video never. The lines stay on this computer (Concept sends nothing anywhere, §22) until the user puts them in a problem report.
/// </summary>
public static class ErrorTextRules
{
    /// <summary>The most of a scene's narration text on an error line (UTF-8 bytes).</summary>
    public const int NarrationMaxBytes = 1024;
}
