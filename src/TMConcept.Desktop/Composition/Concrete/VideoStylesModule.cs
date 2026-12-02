using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Keys;
using TMConcept.Core.Localization;
using TMConcept.Core.Models;
using TMConcept.Core.Notifications;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Templates;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.Notifications;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;
using TMConcept.Storage.Stores;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// What a video's settings resolve to and the services that turn them into tokens, prompt, code check and overlay (S1), the assembler,
/// the quality review and the pipeline (0.1.88, big classes 3: was part of DesktopServices.Build).
/// </summary>
public sealed class VideoStylesModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // S1 (28 Nov 2026): what a video's settings resolve to, what a template or a music choice may hold, and the one provider of a video's
        // settings (its sources are the video page's choice sections, AddVideoChoice).
        services.AddSingleton<Core.Styles.IStyleResolver, Core.Styles.StyleResolver>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplateNameCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplatePaletteCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplateFontCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoStyle>, Core.Styles.TemplateValuesCheck>();
        services.AddSingleton<Core.Styles.IChoiceCheck<Core.Styles.VideoMedia>, Core.Styles.MusicChoiceCheck>();
        services.AddSingleton<Core.Styles.IChoiceProblems<Core.Styles.VideoStyle>, Core.Styles.ChoiceProblems<Core.Styles.VideoStyle>>();
        services.AddSingleton<Core.Styles.IChoiceProblems<Core.Styles.VideoMedia>, Core.Styles.ChoiceProblems<Core.Styles.VideoMedia>>();
        services.AddSingleton<Core.Styles.IVideoSettingsProvider, Core.Styles.VideoSettingsProvider>();
        // The services that turn a video's settings into its tokens, prompt, code check and overlay (S1: no longer static methods taking the resolver).
        services.AddSingleton<Core.Render.IRenderStyleContributor, Core.Render.FinishLayerContributor>();
        services.AddSingleton<Core.Render.IRenderStyleContributor, Core.Render.PixelLayerContributor>();
        services.AddSingleton<Core.Render.IRenderStyleBuilder, Core.Render.RenderStyleBuilder>();
        services.AddSingleton<Core.Videos.IVideoStylePrompt, Core.Videos.VideoStylePrompt>();
        services.AddSingleton<Core.Videos.IVideoCodePrompt, Core.Videos.VideoCodePrompt>();
        services.AddSingleton<Core.Styles.IVideoStyleCheck, Core.Styles.VideoStyleCheck>();
        services.AddSingleton<Core.Styles.IStyleOverlay, Core.Styles.StyleOverlay>();
        services.AddSingleton<Core.Videos.IVideoAssembler, Core.Videos.VideoAssembler>();
        services.AddSingleton<Core.Videos.IQualityReviewer, Core.Videos.QualityReviewer>();
        services.AddSingleton<Core.Videos.IQualityStep, Core.Videos.QualityStep>();
        services.AddSingleton<Core.Videos.IVideoPipeline, Core.Videos.VideoPipeline>();
    }
}
