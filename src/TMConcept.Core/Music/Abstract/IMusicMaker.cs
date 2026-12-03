namespace TMConcept.Core.Music;

/// <summary>
/// Makes one piece of background music from the user's own prompt (0.1.54, the "Müzik üret" page) with the music models the videos use
/// (<see cref="IMusicGenerators"/>: the local ACE-Step 1.5 under the graphics card lock, or an online model) and puts it into "Müziklerim"
/// (<see cref="IMyMusic"/>). With a reference sound its tempo (beats per minute, measured by the app) goes into the request: none of the
/// models takes a sound as input. Failures throw <see cref="MusicGenerationException"/>.
/// </summary>
public interface IMusicMaker
{
    /// <summary>
    /// What a piece of <paramref name="seconds"/> of <paramref name="model"/> costs (0 for the local model), the length really made and in how
    /// many pieces (music 1); <paramref name="sung"/>: it sings the user's words (one piece, never joined).
    /// </summary>
    MusicEstimate Estimate(Models.CatalogModel model, int seconds, bool sung);

    /// <summary>The work folders of the pieces being made now (the start-up sweep never deletes them; every other one is a closed app's leftover).</summary>
    IReadOnlyCollection<string> ActiveFolders { get; }

    /// <summary>
    /// Makes the piece and adds it to the collection; <paramref name="progress"/> gets the stage ("reference", "generate", "save"),
    /// <paramref name="piece"/> how far the model is while it makes the piece (0.1.61, <see cref="MusicGenerationRequest.Progress"/>).
    /// </summary>
    Task<MyMusicEntry> MakeAsync(MusicMakeRequest request, IProgress<string>? progress, IProgress<MusicProgress>? piece, CancellationToken cancellationToken);
}
