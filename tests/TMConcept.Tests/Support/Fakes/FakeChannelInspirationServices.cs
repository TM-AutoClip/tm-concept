using TMConcept.Core.Activity;
using TMConcept.Core.Channels;
using TMConcept.Core.Frames;
using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Fakes;

/// <summary>"Kanaldan esinlen" services for a page test: the given look, writer and stores; the tools are ready and the text model is fixed.</summary>
internal sealed class FakeChannelInspirationServices(IChannelInspirer inspirer, IChannelStyleWriter writer, IChannelTemplateCreator templates,
    ResolvedModel? model, IActivityLog activity, TimeProvider clock, IFrameShapeCatalog frames, IChannelSamplePicker samples) : IChannelInspirationServices
{
    public IChannelInspirer Inspirer => inspirer;

    public IChannelStyleWriter Writer => writer;

    public IChannelTemplateCreator Templates => templates;

    public IActivityLog Activity => activity;

    public TimeProvider Clock => clock;

    public IFrameShapeCatalog Frames => frames;

    public IChannelSamplePicker Samples => samples;

    public Task<bool> EnsureToolsAsync() => Task.FromResult(true);

    public Task<ResolvedModel?> ModelAsync(CancellationToken cancellationToken) => Task.FromResult(model);
}
