using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using TMConcept.Core.Chat;

namespace TMConcept.Core.Images;

/// <summary>The contract of <see cref="ImagePromptBuilder"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IImagePromptBuilder
{
    /// <summary>
    /// Output tokens of the prompts call (thinking included) for <paramref name="scenes"/> scenes: 4 000 as before up to 16 scenes, then
    /// 250 per scene (release 4: a 15-minute video has about 50 scenes, and 4 000 tokens cut its answer after about 25 prompts).
    /// </summary>
    int OutputTokens(int scenes);

    /// <summary>
    /// The user text. With a template, its drawing style is the one illustration style of every image (<paramref name="style"/>), so the
    /// images match what the video code draws in scenes without one. <paramref name="frame"/> (0.1.71): the frame's composition line
    /// (<see cref="Frames.IFrameShape.ImageLine"/>; empty = none): the image model gets the right size, but a prompt written without the shape
    /// composed a tall picture for a wide video. <paramref name="extras"/> (0.1.72, <see cref="ImagePromptExtras"/>): the channel content and the
    /// content kind's setting line, the palette, each scene's narration sentence next to its on-screen line, and the music choice of an unplanned
    /// video; until 0.1.71 the step saw only the channel's name and the on-screen lines, so a picture missed the period and what the scene says.
    /// </summary>
    string User(string channel, IReadOnlyList<string> visuals, Styles.DrawStyle? style = null, bool character = false, string frame = "",
    ImagePromptExtras? extras = null);

    /// <summary>
    /// The one repair request: the same scenes, what the first answer got wrong (<see cref="Check"/>'s findings) and the format again.
    /// </summary>
    string Repair(string channel, IReadOnlyList<string> visuals, Styles.DrawStyle? style, IReadOnlyList<string> problems, bool character = false,
    string frame = "", ImagePromptExtras? extras = null);

    /// <summary>
    /// The answer schema (no minItems: the count is in the prompt and checked in code); <paramref name="chooseStyle"/> (a template without a
    /// style, 0.1.32) adds the required "style" the model chose.
    /// </summary>
    JsonObject Schema(bool chooseStyle = false, bool character = false, bool music = false, Music.IMusicGuide? guide = null);

    /// <summary>
    /// The music an answer chose for an unplanned video (0.1.72, <see cref="Schema"/> with music): only the known tag words are kept
    /// (<see cref="Music.MusicTags"/>); null when the answer has none, so the music keeps its defaults.
    /// </summary>
    Music.MusicHint? ReadMusic(string? answer);

    /// <summary>
    /// The music of an answer as it is kept with the concept's prompts (0.1.72's <c>music.json</c>; music 4: with the whole piece's details),
    /// read back by <see cref="ReadMusic"/>, so a retry reuses what the paid call chose.
    /// </summary>
    string KeepMusic(Music.IMusicHint hint);

    /// <summary>
    /// The recurring character an answer described (F14, 0.1.50; <see cref="Schema"/> with a character): one line of at most
    /// <see cref="Videos.QualityLimits.CharacterMax"/> characters; empty when there is none.
    /// </summary>
    string ReadCharacter(string? answer);

    /// <summary>
    /// Every prompt with the same character description (F14, 0.1.50): added once at its end (a prompt that already carries it is left as it
    /// is, so a kept prompt is never given it twice); no description = the prompts as they are.
    /// </summary>
    IReadOnlyList<string> WithCharacter(IReadOnlyList<string> prompts, string character);

    /// <summary>
    /// The style the model chose (<see cref="Schema"/> with a choice): the preset of a key it named, otherwise its own words (at most
    /// <see cref="StyleMax"/> characters). No preset and empty words when the answer has none.
    /// </summary>
    (Styles.DrawStyle? Preset, string Words) ReadStyle(string? answer);

    /// <summary>
    /// The prompts an answer holds, in its order (fewer than asked, or none): its JSON read tolerantly (<see cref="ModelJson"/>: thinking, a
    /// code fence and text before or after the JSON are skipped), or, when the answer was cut off, every complete item before the cut. A plain
    /// string item (a model that left out the numbers) counts as the scene of its place.
    /// </summary>
    IReadOnlyList<ImagePromptItem> Read(string? answer);

    /// <summary>
    /// What does not fit <paramref name="count"/> scenes (empty = fits): the count, scenes without a prompt or with two, empty prompts and
    /// numbers that are no scene. In English, for the log, the repair request and the error.
    /// </summary>
    IReadOnlyList<string> Check(IReadOnlyList<ImagePromptItem> items, int count);

    /// <summary>The prompts of items that passed <see cref="Check"/>, in scene order (each cut to <see cref="PromptMax"/>).</summary>
    IReadOnlyList<string> Prompts(IReadOnlyList<ImagePromptItem> items, int count);
}
