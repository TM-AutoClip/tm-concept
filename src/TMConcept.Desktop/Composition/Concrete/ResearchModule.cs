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
/// "Araştırmadan" (0.1.22; 0.1.88, big classes 3: was DesktopServices.AddResearch): the fourth source of the concept page and its backends.
/// Wikipedia, Wikidata and the user's addresses are the app's own fetch-based research; Tavily needs the user's own key; the user's MCP servers
/// are reached through the app's minimal MCP client. Nothing here downloads a model.
/// </summary>
public sealed class ResearchModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IConceptSource, Core.Research.ResearchConceptSource>();
        services.AddSingleton<Core.Research.IResearchRun, Core.Research.ResearchRun>();
        services.AddSingleton<TMConcept.Documents.Web.IReadableText, TMConcept.Documents.Web.ReadableText>();
        services.AddSingleton<TMConcept.Documents.Web.WebPageFetcher>();
        services.AddSingleton<TMConcept.Documents.Web.WikipediaFetcher>();
        services.AddSingleton<TMConcept.Documents.Research.WikipediaResearchBackend>();
        services.AddSingleton<TMConcept.Documents.Research.WikidataResearchBackend>();
        services.AddSingleton<TMConcept.Documents.Research.UrlResearchBackend>();
        services.AddSingleton<TMConcept.Documents.Research.TavilyResearchBackend>();
        services.AddSingleton(TMConcept.Documents.Mcp.McpHttpTransport.Network);
        services.AddSingleton<TMConcept.Documents.Mcp.McpConnector>();
        services.AddSingleton<TMConcept.Documents.Mcp.IMcpConnector>(s => s.GetRequiredService<TMConcept.Documents.Mcp.McpConnector>());
        services.AddSingleton<TMConcept.Documents.Research.ResearchBackendSet>();
        services.AddSingleton<TMConcept.Documents.Research.IResearchBackendSet>(s => s.GetRequiredService<TMConcept.Documents.Research.ResearchBackendSet>());
    }
}
