namespace TMConcept.Core.Covers;

/// <summary>
/// Makes one cover (plan 0.1.93) in the order the graphics card needs: the image model is checked (nothing is paid for a cover that cannot be
/// drawn here), the text model writes, the card is freed (a text model that runs here leaves it), the image model takes it and draws, the program writes the hook over the picture. The cover replaces the version's earlier one.
/// The video step calls it after the video is saved; "make the cover again" (0.1.94) calls the same.
/// </summary>
public interface ICoverMaker
{
    /// <summary>
    /// The cover file's full path. Any failure throws (the caller decides what it means: for the video step, a coverless video); what was
    /// paid before it is already in <see cref="CoverJob.Steps"/>.
    /// </summary>
    Task<string> MakeAsync(CoverJob job, CancellationToken cancellationToken);
}
