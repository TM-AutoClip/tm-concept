using Shouldly;
using TMConcept.Desktop.Updates;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// 0.1.100 is the first version with a three-digit part (0.1.75, plan "gece-plani-1-aralik-concept"): versions compare by number, never as
/// text ("0.1.100" sorts before "0.1.99" as text), in the version itself, the "What's new" range and order, and the release notes built in.
/// </summary>
public sealed class ThreeDigitVersionTests
{
    private static readonly IReadOnlyList<VersionNotes> Available = new[] { "0.1.9", "0.1.10", "0.1.98", "0.1.99", "0.1.100", "0.1.101" }
        .Select(v => new VersionNotes(Parse(v), "## English\n\nNotes " + v + "\n\n## Türkçe\n\nNotlar " + v, null)).ToList();

    [Theory]
    [InlineData("0.1.100", "0.1.99")]
    [InlineData("v0.1.100", "v0.1.99")]
    [InlineData("0.1.100+abcdef0", "0.1.99+1234567")]
    [InlineData("0.1.10", "0.1.9")]
    [InlineData("0.2.0", "0.1.100")]
    [InlineData("0.1.100", "0.1.100-beta.1")]
    public void TheFirstIsNewer(string newer, string older)
    {
        Parse(newer).IsNewerThan(Parse(older)).ShouldBeTrue();
        (Parse(newer) > Parse(older)).ShouldBeTrue();
        (Parse(older) < Parse(newer)).ShouldBeTrue();
    }

    [Fact]
    public void ASortedListIsInNumberOrder() =>
        new[] { "0.1.100", "0.1.9", "0.1.99", "0.1.10", "0.1.101" }.Select(Parse).Order().Select(v => v.ToString())
            .ShouldBe(["0.1.9", "0.1.10", "0.1.99", "0.1.100", "0.1.101"]);

    [Fact]
    public void WhatsNewFrom0199To01101ShowsTheThreeDigitVersionsNewestFirst() =>
        new WhatsNewRange().Versions("0.1.99", "0.1.101", Available).Select(n => n.Version.ToString()).ShouldBe(["0.1.101", "0.1.100"]);

    [Fact]
    public void WhatsNewFrom0198To01100IncludesBoth() =>
        new WhatsNewRange().Versions("0.1.98", "0.1.100", Available).Select(n => n.Version.ToString()).ShouldBe(["0.1.100", "0.1.99"]);

    [Fact]
    public void NothingIsShownGoingFrom01100BackTo0199() => new WhatsNewRange().Versions("0.1.100", "0.1.99", Available).ShouldBeEmpty();

    [Fact]
    public void EveryVersionUpTo01100IsInNumberOrder() =>
        new WhatsNewRange().UpTo("0.1.100", Available).Select(n => n.Version.ToString()).ShouldBe(["0.1.100", "0.1.99", "0.1.98", "0.1.10", "0.1.9"]);

    [Fact]
    public void TheBuiltInReleaseNotesAreNewestFirstByNumber()
    {
        var versions = new BundledReleaseNotes().All.Select(n => n.Version).ToList();
        versions.Count.ShouldBeGreaterThan(10);
        versions.ShouldBe(versions.OrderByDescending(v => v).ToList());

        // The file names sort as text (v0.1.10.md before v0.1.9.md); the list does not.
        versions.IndexOf(Parse("0.1.10")).ShouldBeLessThan(versions.IndexOf(Parse("0.1.9")));
    }

    private static AppVersion Parse(string text) => AppVersion.TryParse(text, out var version) ? version : throw new ArgumentException(text);
}
