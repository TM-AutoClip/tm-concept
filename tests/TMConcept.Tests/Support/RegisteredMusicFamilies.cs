using Microsoft.Extensions.DependencyInjection;
using TMConcept.Speech.Music;
using TMConcept.Tests.Desktop;

namespace TMConcept.Tests;

/// <summary>
/// The local music families the app offers, read where the app reads them (S8, 29 Nov 2026): the generators registered in the real composition
/// root (<see cref="ILocalMusicFamilyGenerator"/>), in their order. A test that walks "every family" therefore also proves each is registered.
/// </summary>
internal static class RegisteredMusicFamilies
{
    private static readonly Lazy<IReadOnlyList<LocalMusicFamily>> Families = new(() =>
    {
        using var app = new DesktopHarness();
        return app.Services.GetServices<ILocalMusicFamilyGenerator>().Select(g => g.Family).Distinct().ToList();
    });

    /// <summary>Every registered family.</summary>
    public static IReadOnlyList<LocalMusicFamily> All => Families.Value;

    /// <summary>Stand-ins of the registered generators that only name their family (for a component source built by hand).</summary>
    public static IReadOnlyList<ILocalMusicFamilyGenerator> Generators => [.. All.Select(f => new FamilyOnly(f))];
}
