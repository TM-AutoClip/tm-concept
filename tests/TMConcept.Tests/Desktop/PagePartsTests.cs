using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Channels;
using TMConcept.Core.Concepts;
using TMConcept.Core.Documents;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.References;
using TMConcept.Core.Runs;
using TMConcept.Core.Scenes;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Acceleration;
using TMConcept.Desktop.Concepts;
using TMConcept.Desktop.Documents;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ProfileForm;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The parts the large pages hand their work to (big classes 2): each part on its own, with the app's container (no network, no model, no
/// dialog shown), so a later change of one part is caught where it is.
/// </summary>
public sealed class PagePartsTests
{
    private const string Content = "[on screen: walls]\nThe walls held.\n[on screen: ships]\nThe fleet came.";

    private static readonly CancellationToken None = CancellationToken.None;

    private static ChoiceOption English(DesktopHarness h) => LanguageOptions.For(h.Get<IAppText>()).First(l => l.Value == ContentLanguages.English);

    private static Concept Concept(int number, ConceptStatus status = ConceptStatus.New, string title = "") => new()
    {
        Number = number, Status = status, Title = title.Length > 0 ? title : "Concept " + number, Summary = "s", Content = Content, Language = "en",
    };

    private static DocumentRowViewModel Row(int missing, bool ticked = false, DocumentKind kind = DocumentKind.Pdf) =>
        new(new SourceDocument { Kind = kind, Title = "Doc", Pages = 10 }, "i", string.Empty)
        {
            Checked = ticked,
            Pages = new DocumentPageState(10, 10 - missing, 0, Enumerable.Range(1, missing).ToList(), 100),
        };

    [AvaloniaFact]
    public void TheGraphicsCardSettingsHaveOneNameEachAndTheModelPickerUsesTheSame()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var names = h.Get<IAccelerationNames>();

        // Every value has its own text (the key is the value's name in lower case): a new value without its text is caught here.
        foreach (var value in Enum.GetValues<ImageAcceleration>())
        {
            text.Has("settings.image_acceleration." + value.ToString().ToLowerInvariant()).ShouldBeTrue(value.ToString());
        }

        foreach (var value in Enum.GetValues<OcrAcceleration>())
        {
            text.Has("settings.ocr_acceleration." + value.ToString().ToLowerInvariant()).ShouldBeTrue(value.ToString());
        }

        // A build has the words of its setting (the picker's note and General settings said it with two copies of one switch).
        names.Of(ImageBackend.Cuda).ShouldBe(names.Of(ImageAcceleration.Cuda));
        names.Of(ImageBackend.Vulkan).ShouldBe(names.Of(ImageAcceleration.Vulkan));
        names.Of(ImageBackend.Cpu).ShouldBe(names.Of(ImageAcceleration.Cpu));
        names.Of(ImageBackend.Cpu).ShouldBe(text["settings.image_acceleration.cpu"]);
        names.Of(OcrAcceleration.Processor).ShouldBe(text["settings.ocr_acceleration.processor"]);

        var card = names.Detected(new ImageBackendChoice(ImageBackend.Vulkan, ImageAcceleration.Automatic, new GpuAdapter(GpuVendor.Amd, "Radeon", 16L << 30)));
        card.ShouldBe(text.Format("settings.image_acceleration.detected", "Radeon · 16 GB", names.Of(ImageBackend.Vulkan)));
        names.Detected(new ImageBackendChoice(ImageBackend.Cpu, ImageAcceleration.Automatic, null))
            .ShouldBe(text.Format("settings.image_acceleration.detected", text["settings.image_acceleration.no_card"], names.Of(ImageBackend.Cpu)));
    }

    [AvaloniaFact]
    public void TheProfileFormSaysTheFirstWrongValueInTheFormsOrder()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var form = h.Get<IProfileFormCheck>();
        var language = English(h);
        const string channel = "A channel about the walls of Constantinople and the people who built them.";

        form.Problem(" ", null, null, 180, string.Empty).ShouldBe(text["profile.invalid.name"]);
        form.Problem(new string('x', ProfileLimits.NameMax + 1), language, 60, 180, channel).ShouldBe(text["profile.invalid.name"]);
        form.Problem("Walls", null, 60, 180, channel).ShouldBe(text["profile.invalid.language"]);
        form.Problem("Walls", language, 200, 180, channel).ShouldBe(text.Format("profile.invalid.seconds", ProfileLimits.SecondsMin, 180));
        form.Problem("Walls", language, null, 180, channel).ShouldBe(text.Format("profile.invalid.seconds", ProfileLimits.SecondsMin, 180));
        form.Problem("Walls", language, 60, 180, "  ").ShouldBe(text["profile.invalid.concept"]);
        form.Problem("Walls", language, 60, 180, channel).ShouldBeNull();
    }

    [AvaloniaFact]
    public void TheProfileFormChecksEachDirectionsLengthAgainstItsOwnShapeAndNamesIt()
    {
        // Review of 0.1.90: one check over every shape, the wrong field named by its direction; name, language, content once.
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var form = h.Get<IProfileFormCheck>();
        var language = English(h);
        var frames = h.Get<TMConcept.Core.Frames.IFrameShapeCatalog>();
        var tall = frames.Of(VideoFormat.Vertical);
        var wide = frames.Of(VideoFormat.Horizontal);
        const string channel = "A channel about the walls of Constantinople and the people who built them.";
        (TMConcept.Core.Frames.IFrameShape, decimal?)[] Lengths(decimal? vertical, decimal? horizontal) => [(tall, vertical), (wide, horizontal)];

        form.Problem("Walls", language, Lengths(75, 480), channel).ShouldBeNull();
        form.Problem("Walls", language, Lengths(600, 480), channel)
            .ShouldBe(text.Format("profile.invalid.seconds.shape", text["profile.seconds.vertical"], ProfileLimits.SecondsMin, tall.SecondsMax));
        form.Problem("Walls", language, Lengths(75, null), channel)
            .ShouldBe(text.Format("profile.invalid.seconds.shape", text["profile.seconds.horizontal"], ProfileLimits.SecondsMin, wide.SecondsMax));
        form.Problem("Walls", language, Lengths(75, 600), channel).ShouldBeNull("600 s fits a wide video, not a tall one");
        form.Problem(" ", language, Lengths(600, null), channel).ShouldBe(text["profile.invalid.name"]);
        form.Problem("Walls", null, Lengths(75, 480), channel).ShouldBe(text["profile.invalid.language"]);
        form.Problem("Walls", language, Lengths(75, 480), "  ").ShouldBe(text["profile.invalid.concept"]);
    }

    [AvaloniaFact]
    public void AnOlderConceptIsCheckedAtItsOwnLengthNotTheProfilesLastDirection()
    {
        // Review of 0.1.90: approving a vertical 75 s concept of a profile now set to horizontal 480 s checks the concept's 75 s.
        using var h = new DesktopHarness();
        var warnings = h.Get<TMConcept.Desktop.Concepts.ISceneWarnings>();
        var profile = new Profile
        {
            Name = "p", ContentLanguage = ContentLanguages.English, ConceptText = "x", Format = VideoFormat.Horizontal,
            TargetSecondsVertical = 75, TargetSecondsHorizontal = 480,
        };
        var content = string.Concat(Enumerable.Range(1, 8).Select(i => $"[on screen: picture {i}]\nThe walls stood for a long time.\n"));
        var tall = new TMConcept.Core.Concepts.Concept { Title = "t", Language = ContentLanguages.English, Format = VideoFormat.Vertical, TargetSeconds = 75 };
        var wide = new TMConcept.Core.Concepts.Concept { Title = "w", Language = ContentLanguages.English, Format = VideoFormat.Horizontal, TargetSeconds = 480 };

        warnings.Problems(content, tall, profile).ShouldBeEmpty("eight scenes are enough for 75 s");
        warnings.Problems(content, wide, profile).ShouldContain(p => p.Kind == TMConcept.Core.Concepts.SceneProblemKind.TooFew, "480 s needs more scenes");
        warnings.Line(content, tall, profile).ShouldBeEmpty();
        warnings.Problems(content, tall, null).ShouldBeEmpty("no profile open: no check");
    }

    [AvaloniaFact]
    public void TheChannelDraftSaysWhatItIsNotSureAboutAndCutsItsNames()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var draft = h.Get<IChannelDraftText>();
        var listing = new ChannelListing(string.Empty, "d", null, [], []);
        var unsure = new ChannelInspiration(listing, new ChannelFacts(null, null, null), null, 2, 1, null, "f");

        draft.ChannelName(unsure).ShouldBe(text["inspire.unnamed"]);
        draft.Notes(unsure, fetchPhoto: true).ShouldBe([
            text.Format("inspire.note.listed", 0), text.Format("inspire.note.measured_failed", 2, 3, 1), text["inspire.note.language"],
            text["inspire.note.format"], text["inspire.note.seconds"], text["inspire.note.no_photo"]]);
        draft.Numbers(unsure).ShouldBe(text["inspire.draft.intro"] + "\n" + text["inspire.draft.todo"]);

        var tempo = new ReferenceTempoProfile { CutsPer10Seconds = 4.2, CameraShare = 0.45 };
        var sure = unsure with { Facts = new ChannelFacts(60, VideoFormat.Vertical, "en"), Tempo = tempo, Failed = 0, PhotoFile = "p.jpg" };
        draft.Notes(sure, fetchPhoto: true).ShouldBe([text.Format("inspire.note.listed", 0), text.Format("inspire.note.measured", 2)]);
        draft.Numbers(sure).Split('\n').Length.ShouldBe(5);
        draft.TemplateSummary(tempo, NarrationTempo.Tight).ShouldContain(text["style.tempo.tight"]);

        draft.ProfileName(new string('x', 300)).Length.ShouldBeLessThanOrEqualTo(ProfileLimits.NameMax);
        draft.TemplateName(new string('x', 300)).Length.ShouldBeLessThanOrEqualTo(TMConcept.Core.Styles.VideoStyleLimits.NameMax);
        draft.Step(new ChannelProgress(ChannelStages.Sample, 2, 3, 0.5)).ShouldBe(text.Format("inspire.stage.sample", 2, 3));
    }

    [AvaloniaFact]
    public void TheConceptListsKeepTheStoresOrderAndTheirCards()
    {
        // The lists' order and cards, not the direction (plan 0.1.91, ShapeSwitchTests): every concept is of the chosen direction here.
        using var h = new DesktopHarness(s => s.AddSingleton<TMConcept.Desktop.Shapes.IShapeFilter>(new TMConcept.Tests.Fakes.FakeShapeFilter()));
        var lists = h.Get<IConceptCardLists>();
        lists.AddNew([Concept(1), Concept(3), Concept(2)]);
        lists.New.Select(c => c.Concept.Number).ShouldBe([3, 2, 1]);

        // A concept twice in one batch, or already listed, is listed once.
        var again = lists.New[0].Concept;
        lists.AddNew([again, again]);
        lists.New.Count.ShouldBe(3);

        var two = lists.New[1];
        var (from, index) = lists.Move(two, ConceptStatus.Approved, string.Empty);
        from.ShouldBeSameAs(lists.New);
        index.ShouldBe(1);
        lists.Approved.ShouldBe([two]);
        lists.ApprovedCount.ShouldBe(1);
        lists.Holds(two).ShouldBeTrue();

        // The search hides the approved card but it is still held; a rebuild keeps the card objects and takes their stored status.
        lists.Filter("nothing like it");
        lists.Approved.ShouldBeEmpty();
        lists.Holds(two).ShouldBeTrue();
        // The store lists the highest number first; the rebuild shows its order.
        lists.Apply([Concept(4), Concept(1)], [], open: null, search: string.Empty);
        lists.New.Select(c => c.Concept.Number).ShouldBe([4, 1]);
        lists.Holds(two).ShouldBeFalse();
        lists.ApprovedCount.ShouldBe(0);
    }

    [AvaloniaFact]
    public void ARebuildKeepsTheObjectOfAListedCardAndOfTheOpenOne()
    {
        // The lists' order and cards, not the direction (plan 0.1.91, ShapeSwitchTests): every concept is of the chosen direction here.
        using var h = new DesktopHarness(s => s.AddSingleton<TMConcept.Desktop.Shapes.IShapeFilter>(new TMConcept.Tests.Fakes.FakeShapeFilter()));
        var lists = h.Get<IConceptCardLists>();
        var listed = Concept(1);
        lists.AddNew([listed]);
        var card = lists.New[0];
        var open = new ConceptCardViewModel(Concept(2), h.Get<IAppText>(), h.Get<ISceneFormat>());

        var stored = Concept(1, ConceptStatus.Approved);
        stored.Id = listed.Id;
        var shown = Concept(2, ConceptStatus.New);
        shown.Id = open.Id;
        lists.Apply([shown], [stored], open, string.Empty);

        lists.Approved.Single().ShouldBeSameAs(card);
        card.Concept.Status.ShouldBe(ConceptStatus.Approved);
        lists.New.Single().ShouldBeSameAs(open);
    }

    [AvaloniaFact]
    public void TheEditChecksCleanTheTextAndRefuseWhatCannotBeSaved()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var checks = h.Get<IConceptEditChecks>();
        var (title, summary, content) = checks.Clean("  A title\nwith a break ", " s ", "\r\n" + Content.Replace("\n", "\r\n", StringComparison.Ordinal) + "  \r\n");
        title.ShouldNotContain("\n");
        summary.ShouldBe("s");
        content.ShouldBe(Content);
        checks.Problem(title, content).ShouldBeNull();
        checks.Problem(string.Empty, content).ShouldBe(text["concepts.edit.no_title"]);
        checks.Problem(title, "[on screen: only a picture]").ShouldBe(text["concepts.edit.invalid"]);
    }

    [AvaloniaFact]
    public void TheDetailLinesSayTheStatusAndWhereAReadOnlyConceptIsChanged()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var lines = h.Get<IConceptDetailText>();
        lines.Status(ConceptStatus.Queued).ShouldBe(text["detail.status.queued"]);
        lines.Status(ConceptStatus.Trashed).ShouldBeEmpty();
        lines.Status(null).ShouldBeEmpty();
        lines.ReadOnlyNote(ConceptStatus.Produced).ShouldBe(text["detail.produced"]);
        lines.ReadOnlyNote(ConceptStatus.Approved).ShouldBeEmpty();

        // Only the narration lines are counted (the scene lines are left out): "The walls held. The fleet came." = 6 words.
        var concept = Concept(1);
        var length = TimeSpan.FromSeconds((int)Math.Round(6 / OutputLanguages.Of("en").WordsPerSecond)).ToString(@"m\:ss", text.Culture);
        lines.Meta(concept).ShouldBe(text.Format("detail.meta", 6, length, concept.CreatedAtUtc.ToLocalTime().ToString("d MMM HH:mm", text.Culture)));
    }

    [AvaloniaFact]
    public void TheEditorFieldsTellAChangeAndAnAiResult()
    {
        using var h = new DesktopHarness();
        var editor = h.Get<IConceptEditorFields>();
        h.Get<IConceptEditorFields>().ShouldNotBeSameAs(editor, "each detail panel has its own editor");
        editor.Open("T", "S", Content, "ready", "look-alike", fromAi: false);
        editor.Changed.ShouldBeFalse();
        editor.EditInfo.ShouldBe("ready");
        editor.EditText += "\nMore.";
        editor.Changed.ShouldBeTrue();
        editor.Open("T", "S", Content, string.Empty, string.Empty, fromAi: true);
        editor.Changed.ShouldBeTrue("an AI result is never thrown away without asking");
        editor.EditStatus = "why";
        editor.Close();
        (editor.EditStatus, editor.EditInfo, editor.EditNotice, editor.FromAi).ShouldBe((string.Empty, string.Empty, string.Empty, false));
        editor.EditText.ShouldBe(Content, "closing keeps the texts until the next open");
    }

    [AvaloniaFact]
    public void TheAiEditIsRefusedWithoutAProfileAWishOrAConceptModel()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var call = h.Get<IConceptAiEditCall>();
        var picker = h.Get<StepPickerViewModel>();
        var profile = new Profile { Name = "P", ContentLanguage = ContentLanguages.English };

        call.Refusal(null, "shorter", picker).ShouldBe(text["profile.needed"]);
        call.Refusal(profile, string.Empty, picker).ShouldBe(text["concepts.ai.empty"]);

        // No model is ever chosen for the user (no default model): an empty picker refuses.
        call.Refusal(profile, "shorter", picker).ShouldBe(text["concepts.no_model"]);
    }

    [AvaloniaFact]
    public void TheLibrarysWordsSayAProblemOnlyWhereThePagesLineDoesNot()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var words = h.Get<IDocumentLibraryText>();
        var scanned = new SourceDocument { Kind = DocumentKind.Pdf, PagesWithoutText = 4, Status = DocumentStatus.Ready };
        words.Problem(scanned, pagesKnown: false).ShouldBe(text.Format("documents.problem.image_pages", 4));
        words.Problem(scanned, pagesKnown: true).ShouldBeEmpty();
        words.Problem(new SourceDocument { Kind = DocumentKind.Web, Status = DocumentStatus.NoText }, pagesKnown: true).ShouldBe(text["documents.problem.empty"]);

        words.PagesLine(DocumentPageState.Unknown).ShouldBeEmpty();
        words.PagesLine(new DocumentPageState(700, 680, 120, Enumerable.Range(1, 20).ToList(), 1))
            .ShouldBe(text.Format("documents.pages.state_missing", 680, 700, 20) + text.Format("documents.pages.state_recognized", 120));
        words.Progress(new DocumentProgress("Book", DocumentStage.Extracting, 699, 700)).ShouldBe(text.Format("documents.stage.extracting_count", "Book", 700, 700));
        words.Info(new SourceDocument { Kind = DocumentKind.Pdf, Pages = 3, Chunks = 5, Bytes = 2_500_000 }).ShouldEndWith("2.5 MB");

        // A waiting PDF with a range that is not one of its pages: the red line; with no engine its image pages say so.
        var row = new DocumentImportViewModel("a.pdf", new DocumentProbe(10, "a", 10, 5), 1000) { Range = "20-30" };
        words.Estimate(row, null, 0);
        (row.EstimateIsError, row.CanExtract).ShouldBe((true, false));
        row.Range = string.Empty;
        words.Estimate(row, null, 0);
        row.EstimateIsError.ShouldBeFalse();
        row.Estimate.ShouldContain(text["documents.import.extract.none"]);
    }

    [AvaloniaFact]
    public async Task TheReadBeforeUseTakesTheUsedPdfsAndDoesNotTryTheSamePagesAgain()
    {
        using var h = new DesktopHarness();
        var missing = h.Get<IMissingPageReads>();
        h.Get<IMissingPageReads>().ShouldNotBeSameAs(missing, "each library remembers its own reads");
        var ticked = Row(3, ticked: true);
        var other = Row(2);
        var web = Row(1, ticked: true, kind: DocumentKind.Web);
        missing.Due([ticked, other, web]).ShouldBe([ticked]);
        missing.Due([other]).ShouldBe([other], "none ticked: every document is used");

        // Read and still 3 pages missing: not tried again until more pages are missing.
        missing.Tried([ticked.Id], [ticked]);
        missing.Due([ticked]).ShouldBeEmpty();
        var more = Row(4, ticked: true);
        more.Document.Id = ticked.Id;
        missing.Due([more]).ShouldBe([more]);

        // A declined install of a read before a run is kept; the row's own read does not set it; a ready engine forgets it.
        missing.Declined([ticked]).ShouldBeFalse();
        missing.EngineReady(ready: false, automatic: false);
        missing.Declined([ticked]).ShouldBeFalse();
        missing.EngineReady(ready: false, automatic: true);
        missing.Declined([ticked]).ShouldBeTrue();
        missing.EngineReady(ready: true, automatic: false);
        missing.Declined([ticked]).ShouldBeFalse();

        // A local engine reads without a question.
        var local = h.Get<IModelCatalog>().All.First(m => m.Origin == ModelOrigin.Local);
        (await missing.AllowAsync(local, [ticked], 0)).ShouldBeTrue();
    }

    [Fact]
    public async Task TheBatchTellsEachFailureByNameAndGoesOnAndALineInItsOrder()
    {
        var batch = new FakeBatch();
        var ok = new DocumentAddResult(new SourceDocument { Title = "Ok", Status = DocumentStatus.NoText }, string.Empty);
        (string, DocumentAdd)[] adds =
        [
            ("bad", (_, _, _) => throw new IOException("locked")),
            ("good", (_, _, _) => Task.FromResult(ok)),
        ];
        var (added, line, failed) = await batch.RunAsync(adds, Guid.NewGuid(), new Progress<DocumentProgress>(), ["read 3 pages"], countAdded: true, None);
        added.ShouldBe(1);
        failed.ShouldBeTrue();
        line.ShouldBe("added 1\nno text Ok\nread 3 pages\nbad: locked");

        // A stop ends the batch with its note; the adds after it do not run.
        var ran = 0;
        (string, DocumentAdd)[] stopped =
        [
            ("first", (_, _, _) => throw new OperationCanceledException()),
            ("second", (_, _, _) => { ran++; return Task.FromResult(ok); }),
        ];
        (await batch.RunAsync(stopped, Guid.NewGuid(), new Progress<DocumentProgress>(), [], countAdded: false, None)).Line.ShouldBe("stopped");
        ran.ShouldBe(0);
    }

    [Fact]
    public async Task AnEnginesRunIsEndedWithTheReadsOutcome()
    {
        var engines = new FakeEngines();
        var engine = new PageEngine(new NoRecognizer(), null, "local");
        var result = new DocumentAddResult(new SourceDocument(), string.Empty);
        var told = 0;
        (await engines.RunAsync(engine, () => Task.FromResult(result), _ => { told++; return Task.CompletedTask; })).ShouldBeSameAs(result);
        (told, engines.Ended).ShouldBe((1, (RunStatus.Succeeded, string.Empty)));

        await Should.ThrowAsync<OperationCanceledException>(() => engines.RunAsync(engine, () => throw new OperationCanceledException(), _ => Task.CompletedTask));
        engines.Ended.ShouldBe((RunStatus.Canceled, "canceled"));
        await Should.ThrowAsync<IOException>(() => engines.RunAsync(engine, () => throw new IOException("disk"), _ => Task.CompletedTask));
        engines.Ended.ShouldBe((RunStatus.Failed, "disk"));

        // No engine (a PDF without image pages): nothing to end.
        engines.Ended = default;
        await engines.RunAsync(null, () => Task.FromResult(result), _ => Task.CompletedTask);
        engines.Ended.ShouldBe(default);
    }

    [AvaloniaFact]
    public async Task ThePlanLineIsEmptyWithoutAModelAndRedForARangeThatIsNotOne()
    {
        using var h = new DesktopHarness();
        var text = h.Get<IAppText>();
        var estimates = h.Get<IDocumentRunEstimates>();
        var profile = new Profile { Name = "P", ContentLanguage = ContentLanguages.English };
        var model = h.Get<IModelCatalog>().All.First();
        (await estimates.PlanAsync(profile, null, true, string.Empty, false, 1, [])).ShouldBe((string.Empty, false));
        (await estimates.PlanAsync(profile, model, true, "9-x", false, 1, [])).ShouldBe((text["documents.plan.pages_invalid"], true));
        (await estimates.FindEstimateAsync(null, model, true, string.Empty, [], 3, null, false)).ShouldBe(string.Empty);
    }

    [AvaloniaFact]
    public async Task AChannelPhotoIsCopiedUnderTheProfilesIdAndARenameLeavesItBehind()
    {
        using var h = new DesktopHarness();
        var photos = h.Get<IChannelPhotoFiles>();
        var source = Path.Combine(h.Paths.DataDirectory, "picked.PNG");
        await File.WriteAllBytesAsync(source, [1, 2, 3]);
        var profile = new Profile { Name = "Walls" };
        var fresh = new List<string>();

        var stored = await photos.CopyAsync(source, profile, fresh);
        fresh.Count.ShouldBe(1);
        Path.GetFileName(stored).ShouldStartWith(profile.Id.ToString("N") + "-");
        Path.GetExtension(stored).ShouldBe(".png");
        photos.Stored(new Profile { ChannelPhoto = stored }).ShouldBe(fresh[0]);

        // The same picture again: the file is there already and belongs to the stored row (not listed as made by this save).
        var again = new List<string>();
        (await photos.CopyAsync(source, profile, again)).ShouldBe(stored);
        again.ShouldBeEmpty();

        photos.LeftBehind(stored, "Walls").ShouldBeNull();
        photos.LeftBehind(stored, "Towers").ShouldBe(fresh[0]);
        photos.DeleteCopies(fresh);
        File.Exists(fresh[0]).ShouldBeFalse();
        photos.LeftBehind(stored, "Towers").ShouldBeNull("a missing photo is not moved");
    }

    private sealed class FakeBatch : DocumentAddBatchBase
    {
        protected override IEnumerable<string> Noted(DocumentAddResult result) =>
            result.Document.Status == DocumentStatus.NoText ? new[] { "no text " + result.Document.Title } : Array.Empty<string>();

        protected override string Rejected(DocumentRejectedException error) => "refused";

        protected override string Failed(Exception error) => error.Message;

        protected override string NotReady(ModelNotReadyException error) => "not ready";

        protected override string Stopped() => "stopped";

        protected override string Added(int count) => "added " + count;
    }

    private sealed class FakeEngines : PageReadEnginesBase
    {
        public (RunStatus Status, string Error) Ended { get; set; }

        public override CatalogModel? TextModel(StepPickerViewModel? picker) => null;

        public override Task<PageEngine?> StartAsync(StepPickerViewModel? picker, Guid profile, string name, int pages, ICollection<string> notes,
            CancellationToken cancellationToken) => Task.FromResult<PageEngine?>(null);

        protected override Task FinishAsync(PageEngine engine, RunStatus status, string error)
        {
            Ended = (status, error);
            return Task.CompletedTask;
        }
    }

    private sealed class NoRecognizer : IPageTextRecognizer
    {
        public string Source => "ocr:test";

        public int Recognized => 0;

        public int Failed => 0;

        public Task<PageRecognition> RecognizeAsync(PageImage page, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
