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
/// The scene transitions, the drawing styles, the plan rules and the scene planner (0.1.88, big classes 3: was part of
/// DesktopServices.Build; S7: one class per transition, a new transition is a new registration here).
/// </summary>
public sealed class SceneStylesModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        // S7 (code layout report, B17 + B18): one class per scene transition (a new transition is a new registration here) and the drawing
        // styles with the look in effect resolved in one place.
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.CutTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.CrossfadeTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.BlurDissolveTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.SlideTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.WipeTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.PushTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.ZoomThroughTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.DissolveTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.IrisTransition>();
        services.AddSingleton<Core.Scenes.ITransition, Core.Scenes.BlocksTransition>();
        services.AddSingleton<Core.Scenes.ITransitionCatalog, Core.Scenes.TransitionCatalog>();
        services.AddSingleton<Core.Styles.IDrawStyleCatalog, Core.Styles.DrawStyleCatalog>();
        services.AddSingleton<Core.Styles.ILookResolver, Core.Styles.LookResolver>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.BackgroundShareRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.RepeatedShotRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.BeatsPerSentenceRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.LabelWordsRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.SubtitleAreaRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.ActionPointsRule>();
        services.AddSingleton<Core.Plans.IPlanRule, Core.Plans.TempoTargetRule>();
        services.AddSingleton<Core.Plans.IPlanReader, Core.Plans.PlanReader>();
        services.AddSingleton<Core.Plans.IPlanPrompt, Core.Plans.PlanPrompt>();
        services.AddSingleton<Core.Plans.IScenePlanner, Core.Plans.ScenePlanner>();
    }
}
