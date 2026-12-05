using Microsoft.Extensions.DependencyInjection;
using TMConcept.Desktop.Acceleration;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Concepts;
using TMConcept.Desktop.Documents;
using TMConcept.Desktop.ProfileForm;
using TMConcept.Desktop.Videos;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// The parts of the large pages (big classes 2). A part that keeps a page's own state (what it asked once, the newest of its estimates, the
/// lists it shows) is transient, so each page gets its own; a part without state is one for the app.
/// </summary>
public sealed class PagePartsModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The concept page's library and detail panel (moved here from the app's list; the page, a singleton, gets its own).
        services.AddTransient<DocumentLibraryViewModel>();
        services.AddTransient<ConceptDetailViewModel>();

        // Settings → General and the model picker's note: the graphics card settings' words; the installed list.
        services.AddSingleton<IAccelerationNames, AccelerationNames>();
        services.AddSingleton<IInstalledComponentList, InstalledComponentList>();

        // Plan 0.1.91: the "Dikey | Yatay" switch on top of the Concepts, video and Produced pages (each page its own, one choice behind them).
        services.AddTransient<IFrameShapeSwitchViewModel, FrameShapeSwitchViewModel>();
        services.AddSingleton<Shapes.IShapeFilter, Shapes.ShapeFilter>();

        // The concept page: its two lists.
        services.AddTransient<IConceptCardLists, ConceptCardLists>();

        // The concept detail panel: its editor's fields (its own per panel), its lines, the edit's checks, the Save and the AI edit call.
        services.AddTransient<IConceptEditorFields, ConceptEditorFieldsViewModel>();
        services.AddSingleton<IConceptDetailText, ConceptDetailText>();
        services.AddSingleton<IConceptEditChecks, ConceptEditChecks>();
        services.AddSingleton<IConceptTextSave, ConceptTextSave>();
        services.AddSingleton<IConceptAiEditCall, ConceptAiEditCall>();

        // The "From documents" section: its plan and price lines (each section keeps its newest request).
        services.AddTransient<IDocumentRunEstimates, DocumentRunEstimates>();

        // The document library: its waiting PDFs, its engine of scanned pages and its read before use (each keeps what it asked once in this app
        // run, so each library gets its own), its words, removals, batch of adds and meaning search.
        services.AddTransient<IDocumentImports, DocumentImportsViewModel>();
        services.AddTransient<IPageReadEngines, PageReadEngines>();
        services.AddTransient<IMissingPageReads, MissingPageReads>();
        services.AddSingleton<IDocumentLibraryText, DocumentLibraryText>();
        services.AddSingleton<IDocumentRemoval, DocumentRemoval>();
        services.AddSingleton<IDocumentAddBatch, DocumentAddBatch>();
        services.AddSingleton<IDocumentIndexing, DocumentIndexing>();

        // Produced videos: a version's details, concept text and scenes.
        services.AddSingleton<IVideoDetails, VideoDetails>();

        // The profile form and "Kanaldan esinlen": one rule for the required values, the channel photo's files, the draft's words.
        services.AddSingleton<IProfileFormCheck, ProfileFormCheck>();
        services.AddSingleton<IChannelPhotoFiles, ChannelPhotoFiles>();
        services.AddSingleton<IChannelDraftText, ChannelDraftText>();
    }
}
