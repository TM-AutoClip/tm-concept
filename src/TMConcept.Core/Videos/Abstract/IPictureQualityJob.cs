using TMConcept.Core.Models;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="PictureQualityJob"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPictureQualityJob
{
    /// <summary>See <see cref="PictureQualityJob.Reviewer"/>.</summary>
    ResolvedModel Reviewer { get; }

    /// <summary>See <see cref="PictureQualityJob.Loop"/>.</summary>
    bool Loop { get; }

    /// <summary>See <see cref="PictureQualityJob.Pictures"/>.</summary>
    IReadOnlyList<QualityPicture> Pictures { get; }

    /// <summary>See <see cref="PictureQualityJob.Scenes"/>.</summary>
    int Scenes { get; }

    /// <summary>See <see cref="PictureQualityJob.Character"/>.</summary>
    string Character { get; }

    /// <summary>See <see cref="PictureQualityJob.CharacterSheet"/>.</summary>
    Func<CancellationToken, Task<string?>>? CharacterSheet { get; }

    /// <summary>See <see cref="PictureQualityJob.Redraw"/>.</summary>
    Func<IReadOnlyList<QualityFinding>, CancellationToken, Task<IReadOnlyList<int>>> Redraw { get; }

    /// <summary>See <see cref="PictureQualityJob.Steps"/>.</summary>
    IVideoStepProgress Steps { get; }

    /// <summary>See <see cref="PictureQualityJob.VideoId"/>.</summary>
    Guid VideoId { get; }

    /// <summary>See <see cref="PictureQualityJob.Report"/>.</summary>
    QualityReport Report { get; }
}
