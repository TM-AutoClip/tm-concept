using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.ProfileForm;

/// <summary>
/// The channel photo's files in the library (0.1.19; big classes 2: a part of <see cref="ProfileViewModel"/>): the copy under the profile's
/// photo folder, whose name carries the profile's id (two profiles of the same name never share it), the old copy a save replaces, and a
/// renamed profile's photo left in the old name's folder (0.1.76, plan L9).
/// </summary>
public interface IChannelPhotoFiles
{
    /// <summary>Reads <paramref name="file"/> as an image; throws when the decoder cannot read it or the file is locked.</summary>
    void Check(string file);

    /// <summary>The full path of the stored channel photo; null when there is none or its record points outside the library.</summary>
    string? Stored(Profile profile);

    /// <summary>
    /// The stored photo <paramref name="stored"/> when it lies outside the photo folder of <paramref name="name"/> (a rename); null when there
    /// is none, it is missing or it is in place already.
    /// </summary>
    string? LeftBehind(string? stored, string name);

    /// <summary>
    /// Copies the photo <paramref name="source"/> into <paramref name="profile"/>'s photo folder; the stored relative path. A file this call
    /// creates is added to <paramref name="fresh"/> (one already there, the same content under the same name, is left alone and not listed:
    /// it belongs to the stored row).
    /// </summary>
    Task<string> CopyAsync(string source, Profile profile, ICollection<string> fresh);

    /// <summary>Deletes the copies a failed save made (a failure is logged; the save's own error is what is shown).</summary>
    void DeleteCopies(IEnumerable<string> fresh);

    /// <summary>
    /// Deletes a copy that <paramref name="owner"/> no longer points at, unless another profile still does, with the photo folder and profile
    /// folder it emptied (a failure is logged and shown in the activity panel; the profile is saved).
    /// </summary>
    Task DeleteOldAsync(string stored, Guid owner);
}
