using TMConcept.Core.Activity;
using TMConcept.Core.Channels;
using TMConcept.Core.Components;
using TMConcept.Core.Frames;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Startup;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The services of "Kanaldan esinlen" from DI (code layout 4, 0.1.87: the tool install and the model choice were two delegates the composition
/// root built; the same steps are here, unchanged).
/// </summary>
public sealed class ChannelInspirationServices(IChannelInspirer inspirer, IChannelStyleWriter writer, IChannelTemplateCreator templates,
    IComponentInstallFlow install, ICurrentProfile session, IStepModelResolver resolver, IActivityLog activity, TimeProvider clock,
    IFrameShapeCatalog frames, IChannelSamplePicker samples, Core.Profiles.IChoiceScopes scopes) : IChannelInspirationServices
{
    /// <inheritdoc />
    public IChannelInspirer Inspirer => inspirer;

    /// <inheritdoc />
    public IChannelStyleWriter Writer => writer;

    /// <inheritdoc />
    public IChannelTemplateCreator Templates => templates;

    /// <inheritdoc />
    public IActivityLog Activity => activity;

    /// <inheritdoc />
    public TimeProvider Clock => clock;

    /// <inheritdoc />
    public IFrameShapeCatalog Frames => frames;

    /// <inheritdoc />
    public IChannelSamplePicker Samples => samples;

    /// <inheritdoc />
    public async Task<bool> EnsureToolsAsync()
    {
        var outcome = await install.EnsureAsync([ComponentCodes.Ffmpeg, ComponentCodes.VideoDownloader], "install.purpose.channel", null,
            CancellationToken.None).ConfigureAwait(true);
        return outcome.Ready;
    }

    /// <inheritdoc />
    public async Task<ResolvedModel?> ModelAsync(CancellationToken cancellationToken)
    {
        if (session.Profile is not { } profile)
        {
            return null;
        }

        var choice = await resolver.ChoiceAsync(PipelineSteps.Concepts, scopes.Selected(profile), cancellationToken).ConfigureAwait(false);
        if (StepModelResolver.IsOff(choice))
        {
            return null;
        }

        try
        {
            var model = await resolver.ResolveAsync(PipelineSteps.Concepts, choice, cancellationToken).ConfigureAwait(false);
            return model.Model.Capabilities.HasFlag(ModelCapability.Chat) ? model : null;
        }
        catch (ModelNotReadyException)
        {
            return null;
        }
    }
}
