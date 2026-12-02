using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Settings;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// S3 (28 Nov 2026, B11 of the code layout report): every set of terms (the Remotion licence, the Supertonic terms, a model's licence that is
/// not plainly commercial) is a class from DI, asked only by the gate, in its order, once; the answers go into one set.
/// </summary>
public sealed class LicenseTermsTests
{
    [Fact]
    public async Task EachTermsAreAskedOnceInTheirOrderAndKeptInTheOneSet()
    {
        var confirm = new FakeConfirm();
        using var h = new DesktopHarness(s => s.AddSingleton<IConfirmDialog>(confirm));
        await FirstRunTests.CreateAsync(h);
        var gate = h.Get<IModelStartGate>();
        var text = h.Get<IAppText>();
        var catalog = h.Get<IModelCatalog>();
        var supertonic = catalog.Find(ModelProviders.Local, "supertonic").ShouldNotBeNull();
        var nonCommercial = catalog.Find(ModelProviders.Local, "xtts-v2").ShouldNotBeNull();

        (await gate.AcceptLicensesAsync(supertonic, EngineKind.Remotion)).ShouldBeTrue();
        confirm.Asked.ShouldBe([text["engines.license.title"], text["speech.supertonic.license.title"]], "the engine's licence first, then the voice's terms");

        // Kept: never asked again, whatever page asks.
        (await gate.AcceptLicensesAsync(supertonic, EngineKind.Remotion)).ShouldBeTrue();
        (await gate.AcceptLicensesAsync(supertonic)).ShouldBeTrue();
        confirm.Asked.Count.ShouldBe(2);

        // An engine without a licence of its own asks nothing; a declined licence keeps nothing.
        confirm.Answers.Enqueue(false);
        (await gate.AcceptLicensesAsync(nonCommercial, EngineKind.HyperFrames)).ShouldBeFalse();
        confirm.Asked[^1].ShouldBe(text.Format("models.license.title", nonCommercial.Name));
        h.Get<IAppSession>().Settings.AcceptedLicenses.ShouldBe([LicenseTermKeys.Remotion, LicenseTermKeys.Supertonic]);

        (await gate.AcceptLicensesAsync(nonCommercial)).ShouldBeTrue();
        h.Get<IAppSession>().Settings.AcceptedLicenses.ShouldBe([LicenseTermKeys.Remotion, LicenseTermKeys.Supertonic, "local/xtts-v2"]);
    }
}
