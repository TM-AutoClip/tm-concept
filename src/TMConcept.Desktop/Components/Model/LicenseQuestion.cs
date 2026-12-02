namespace TMConcept.Desktop.Components;

/// <summary>
/// One licence question (S3, B11): the key the answer is kept under (<see cref="Core.Settings.AppSettings.AcceptedLicenses"/>), the window's
/// title and message, and the name the log gives it.
/// </summary>
/// <param name="Key">The key of the accepted terms.</param>
/// <param name="Title">The question window's title.</param>
/// <param name="Message">The terms as the question says them.</param>
/// <param name="LogName">What the log calls them ("the Remotion license", "the license of local/xtts-v2 (cpml)").</param>
public sealed record LicenseQuestion(string Key, string Title, string Message, string LogName) : ILicenseQuestion;
