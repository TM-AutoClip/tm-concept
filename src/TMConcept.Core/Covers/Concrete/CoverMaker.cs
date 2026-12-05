using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// <see cref="ICoverMaker"/> (plan 0.1.93): the image model is checked first (<see cref="ICoverImageSource.Check"/>: a cover that cannot be
/// drawn here costs no text call), the text model writes (<see cref="ICoverWriter"/>), a text model that runs here leaves the card
/// (<see cref="IGpuCoordinator.FreeAsync"/>; an online text model leaves the idle image model of the scenes on it, often the cover's own),
/// the image model draws at the shape's cover size (<see cref="ICoverImageSource"/>, its
/// own lease), the program writes the hook over the picture (<see cref="ITextLayerRenderer"/>). The new cover is written next to the old one
/// and moved over it, so the old file is gone for good only once the new one exists; the drawn picture without words and a half-written
/// cover are intermediate files and are deleted permanently whatever happens. <c>cover.json</c> says how the cover was made.
/// </summary>
public sealed class CoverMaker(ICoverWriter writer, ICoverImageSource images, ITextLayerRenderer layer, IGpuCoordinator gpu, ILogger<CoverMaker> logger)
    : ICoverMaker
{
    /// <summary>The picture without words while the cover is made (deleted afterwards).</summary>
    public const string PictureFile = "cover-picture.png";

    /// <summary>The suffix of the cover while it is written (moved over the cover when done).</summary>
    public const string PartSuffix = ".part";

    private static readonly JsonSerializerOptions Indented = new(Render.CoreJsonContext.Default.Options) { WriteIndented = true };

    /// <inheritdoc />
    public async Task<string> MakeAsync(CoverJob job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var steps = job.Steps;
        steps.Report(VideoStepKind.Cover, 0);
        images.Check(job.ImageModel);
        var text = await writer.WriteAsync(job.Brief, job.TextModel, steps, cancellationToken).ConfigureAwait(false);
        steps.Report(VideoStepKind.Cover, 0.25);

        // The graphics card does one job at a time: a text model that runs here (it stays loaded after its answer) leaves it before the
        // image model takes it (the developer's order of 0.1.93: text model writes → text model unloaded → lease → picture). An online text
        // model never was on the card: freeing it then would only unload the scenes' idle image model and load it again at once.
        if (job.TextModel.Model.RunsHere)
        {
            await gpu.FreeAsync(cancellationToken).ConfigureAwait(false);
        }

        var (width, height) = job.Shape.CoverSize;
        Directory.CreateDirectory(job.Folder);
        var picture = Path.Combine(job.Folder, PictureFile);
        var cover = Path.Combine(job.Folder, VideoFolders.CoverFile);
        var part = cover + PartSuffix;
        try
        {
            var drawn = await images.DrawAsync(new ImageRequest(text.ImagePrompt, width, height, picture, job.ImageModel), cancellationToken).ConfigureAwait(false);
            steps.Spend(new VideoCost { VideoId = job.Brief.VideoId, Step = PipelineSteps.CoverImage, Usd = drawn.CostUsd, Exact = drawn.CostUsd == 0 });
            steps.Report(VideoStepKind.Cover, 0.8);
            await layer.RenderAsync(new TextLayerRequest(picture, part, width, height, text.Hook, text.Layout, job.Brief.Language), cancellationToken).ConfigureAwait(false);

            // The new cover replaces the old one: the old file is overwritten (gone for good, no recycle bin; plan 0.1.93).
            File.Move(part, cover, overwrite: true);
            var info = new CoverFile(text.Hook, text.ImagePrompt, text.Layout.ToString().ToLowerInvariant(), text.RiskZone.ToString().ToLowerInvariant(),
                Name(job.TextModel), Name(job.ImageModel), width, height);
            await File.WriteAllTextAsync(Path.Combine(job.Folder, VideoFolders.CoverInfoFile),
                JsonSerializer.Serialize(info, Indented.GetTypeInfo(typeof(CoverFile))), cancellationToken).ConfigureAwait(false);
            steps.Finish(VideoStepKind.Cover);
            logger.LogInformation("Cover made: {Width}x{Height}, text {Text}, picture {Image}", width, height, info.TextModel, info.ImageModel);
            return cover;
        }
        finally
        {
            Delete(picture);
            Delete(part);
        }
    }

    private static string Name(ResolvedModel model) => model.Model.Provider + "/" + model.Model.Id;

    private void Delete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "An intermediate cover file could not be removed");
        }
    }
}
