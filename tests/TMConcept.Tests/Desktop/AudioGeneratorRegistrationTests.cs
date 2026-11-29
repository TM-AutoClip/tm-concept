using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Speech.Music;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// One sound generator contract and the families from DI (S8, 29 Nov 2026; report B14): every registered generator says what it makes, every
/// music model of the catalog has exactly one generator that makes its music, none makes sound effects yet (the effects step adds them), and
/// the local music families are the registered generators themselves, so their components exist exactly for them.
/// </summary>
public sealed class AudioGeneratorRegistrationTests
{
    [Fact]
    public void EveryMusicModelHasOneGeneratorAndNoneMakesEffectsYet()
    {
        using var app = new DesktopHarness();
        var generators = app.Services.GetServices<IAudioGenerator>().ToList();
        var music = app.Get<IModelCatalog>().All.Where(m => m.Capabilities.HasFlag(ModelCapability.Music)).ToList();

        generators.ShouldAllBe(g => g.Kinds == AudioKind.Music);
        music.ShouldNotBeEmpty();
        foreach (var model in music)
        {
            generators.Count(g => g.Handles(model, AudioKind.Music)).ShouldBe(1, ModelBase.KeyOf(model));
            generators.ShouldAllBe(g => !g.Handles(model, AudioKind.Effect) && !g.Handles(model, AudioKind.None), ModelBase.KeyOf(model));
            app.Get<IMusicGenerators>().For(model).ShouldNotBeNull(ModelBase.KeyOf(model));
        }
    }

    [Fact]
    public void TheFamiliesAreTheRegisteredGeneratorsAndEachHasItsComponents()
    {
        using var app = new DesktopHarness();
        var families = app.Services.GetServices<ILocalMusicFamilyGenerator>().ToList();
        var generators = app.Services.GetServices<IAudioGenerator>().ToList();

        families.Select(f => f.Family.Key).ShouldBe(["musicgen", "magnet", "audioldm2", "diffrhythm", "diffrhythm-1.0", "songgeneration", "yue2", "yue"]);
        families.ShouldAllBe(f => generators.Any(g => ReferenceEquals(g, f)), "one instance: the generator is the family");
        var codes = app.Services.GetServices<IComponentSource>().OfType<LocalMusicComponentSource>().ShouldHaveSingleItem().Components
            .Select(c => c.Code).ToHashSet();
        foreach (var variant in families.SelectMany(f => f.Family.Variants))
        {
            codes.ShouldContain(ComponentCodes.MusicModelPrefix + variant.Id);
        }
    }
}
