namespace TMConcept.Core.Plans;

/// <summary>
/// The guide of the generated piece's music model in the plan prompt (music 4, 3 Dec 2026; TODO "Müzik üretimi" (6): the coding model gets a
/// short usage guide of the chosen music model when it writes the music): the model's own guide (<see cref="Music.IMusicModelGuide"/>: prompt
/// language and layout, the details it reads, singing, length, settings) and, when the model reads details the app's words can say, the
/// top-level "music" object of the whole piece (<see cref="Music.IMusicPieceFormat"/>). Only with music hints and a guide: library music and a
/// video without music get nothing here. Right after the scene hints (<see cref="PlanMusicSection"/>).
/// </summary>
public sealed class PlanMusicGuideSection : PlanPromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 41;

    /// <inheritdoc />
    protected override string Write(PlanPromptContext context)
    {
        if (!context.Music || context.MusicGuide is not { } guide)
        {
            return string.Empty;
        }

        var ask = guide.Ask.Length == 0
            ? "The scene hints are all it is asked; the model's guide only tells you what it can make.\n"
            : "Also describe the whole piece once in the top-level \"music\" object, in these words only, fitting the story's feeling (the "
                + "user's own music choices come first; yours fill only what they leave open):\n" + guide.Ask;
        return guide.Text + ask;
    }
}
