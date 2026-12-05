using TMConcept.Core.Frames;
using TMConcept.Core.Models;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Covers;

/// <summary>
/// One cover to make (plan 0.1.93): what it is written from, the cover text model and the cover image model (each with its key), the
/// version folder it goes into (full path; <see cref="VideoFolders.CoverFile"/> and <see cref="VideoFolders.CoverInfoFile"/>), the video's
/// picture shape (its <see cref="IFrameShape.CoverSize"/>) and where its progress and money are reported.
/// </summary>
public sealed record CoverJob(CoverBrief Brief, ResolvedModel TextModel, ResolvedModel ImageModel, string Folder, IFrameShape Shape, IVideoStepProgress Steps)
    : ICoverJob;
