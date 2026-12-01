using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// §36 (KURALLAR): what a format means (its prompt word, its render size, its texts) comes from its <c>IFrameShape</c>; no source file decides
/// it with a ternary, an <c>if</c> or a <c>switch</c> on a format value (<c>format == VideoFormat.Vertical ? … : …</c>,
/// <c>case VideoFormat.Vertical:</c>, <c>VideoFormat.Horizontal =&gt; …</c>). Six such ternaries were left after 0.1.71 (concept and channel
/// prompts, render size, channel draft text); they moved to the shapes on 1 Dec 2026 and this test keeps them out. 0.1.75: the source is read
/// with Roslyn's syntax tree (a ternary or a condition over several lines and a switch are found too; comments and strings are not code).
/// Choosing a format from something else (<c>Vertical ? VideoFormat.Vertical : VideoFormat.Horizontal</c>, a check box, a video's width) is
/// not a branch on it: only the condition, the switch's labels and arms are looked at.
/// </summary>
public sealed class NoBranchOnVideoFormatTests
{
    [Fact]
    public void NoSourceFileBranchesOnTheVideoFormat()
    {
        var files = RepositoryFiles.Sources("*.cs").Where(p => !p.Contains("/Migrations/", StringComparison.Ordinal)).ToList();
        files.Count.ShouldBeGreaterThan(100);

        var found = new List<string>();
        foreach (var file in files)
        {
            var text = File.ReadAllText(Path.Combine(RepositoryFiles.Root, file));
            found.AddRange(Branches(text).Select(b => file + ":" + b));
        }

        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    [Theory]
    [InlineData("var shape = format == VideoFormat.Vertical ? \"a\" : \"b\";")]
    [InlineData("var (w, h) = format == Profiles.VideoFormat.Vertical ? (1080, 1920) : (1920, 1080);")]
    [InlineData("var x = new Dictionary<string, string?> { [\"format\"] = input.Profile.Format == VideoFormat.Vertical ? words[\"vertical\"] : words[\"horizontal\"] };")]
    [InlineData("lines.Add(_text[format == VideoFormat.Vertical ? \"x.vertical\" : \"x.horizontal\"]);")]
    [InlineData("var w = VideoFormat.Horizontal != profile.Format ? 1080 : 1920;")]
    [InlineData("if (profile.Format == VideoFormat.Horizontal) { w = 1; }")]
    [InlineData("var tall = format is VideoFormat.Vertical ? 1 : 2;")]
    [InlineData("var tall = format\n    == VideoFormat.Vertical\n    ? 1\n    : 2;")]
    [InlineData("if (a &&\n    profile.Format is VideoFormat.Vertical or VideoFormat.Horizontal) { w = 1; }")]
    [InlineData("switch (format) { case VideoFormat.Vertical: w = 1; break; }")]
    [InlineData("var w = format switch { VideoFormat.Vertical => 1080, _ => 1920 };")]
    [InlineData("var w = format switch { Profiles.VideoFormat.Horizontal => 1920, _ => 1080 };")]
    [InlineData("while (format != VideoFormat.Vertical) { }")]
    public void ABranchOnTheFormatIsFound(string line) => Branches(Wrapped(line)).ShouldNotBeEmpty();

    [Theory]
    [InlineData("var f = Vertical ? VideoFormat.Vertical : VideoFormat.Horizontal;")]
    [InlineData("Vertical = profile.Format == VideoFormat.Vertical;")]
    [InlineData("var limit = frames.Of(format ?? VideoFormat.Vertical).SecondsMax;")]
    [InlineData("return video.Height > video.Width ? VideoFormat.Vertical : VideoFormat.Horizontal;")]
    [InlineData("// var shape = format == VideoFormat.Vertical ? \"a\" : \"b\";")]
    [InlineData("var s = \"format == VideoFormat.Vertical ? a : b\";")]
    [InlineData("if (shape.Format == other.Format) { w = 1; }")]
    public void ChoosingAFormatIsNotFound(string line) => Branches(Wrapped(line)).ShouldBeEmpty();

    /// <summary>The line and the code of every branch on a format value in <paramref name="source"/>.</summary>
    private static IEnumerable<string> Branches(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        foreach (var node in root.DescendantNodes())
        {
            var tested = node switch
            {
                ConditionalExpressionSyntax ternary => ternary.Condition,
                IfStatementSyntax branch => branch.Condition,
                WhileStatementSyntax loop => loop.Condition,
                DoStatementSyntax loop => loop.Condition,
                SwitchStatementSyntax statement => statement.Sections.SelectMany(s => s.Labels).FirstOrDefault(NamesAFormat),
                SwitchExpressionSyntax expression => expression.Arms.FirstOrDefault(a => NamesAFormat(a.Pattern) || (a.WhenClause is { } w && NamesAFormat(w))),
                _ => (SyntaxNode?)null,
            };
            if (tested is not null && NamesAFormat(tested))
            {
                var line = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                yield return line.ToString(System.Globalization.CultureInfo.InvariantCulture) + ": " + Shorten(node.ToString());
            }
        }
    }

    /// <summary>
    /// Whether <paramref name="node"/> names a format value (<c>VideoFormat.X</c>, qualified or not): an expression, or a name the parser read
    /// as a type (<c>format is VideoFormat.Vertical ? … : …</c>).
    /// </summary>
    private static bool NamesAFormat(SyntaxNode node) =>
        node.DescendantNodesAndSelf().Any(n => n switch
        {
            MemberAccessExpressionSyntax member => IsFormatType(member.Expression),
            QualifiedNameSyntax qualified => IsFormatType(qualified.Left),
            _ => false,
        });

    private static bool IsFormatType(SyntaxNode node) => node switch
    {
        IdentifierNameSyntax name => name.Identifier.ValueText == "VideoFormat",
        MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText == "VideoFormat",
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText == "VideoFormat",
        _ => false,
    };

    private static string Shorten(string code)
    {
        var flat = string.Join(' ', code.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()));
        return flat.Length > 160 ? flat[..160] + "…" : flat;
    }

    private static string Wrapped(string line) => "class C { void M() {\n" + line + "\n} }";
}
