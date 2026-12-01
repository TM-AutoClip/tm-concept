using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// The developer's decision of the slowness report (0.1.80): EF Core only, no WAL, no PRAGMA, no SQL by hand. No source file holds a PRAGMA
/// statement or names the journal mode or a WAL checkpoint in a string, and no code names a journal mode (reading a pragma through EF Core's
/// table-valued view, such as <c>pragma_secure_delete</c>, is a read of a value, not a statement, and stays allowed). The source is read with
/// Roslyn: comments and the <c>#pragma warning</c> directive are not strings.
/// </summary>
public sealed partial class NoJournalModeTests
{
    [Fact]
    public void NoSourceFileSetsAJournalModeOrRunsAPragma()
    {
        var files = RepositoryFiles.Sources("*.cs");
        files.Count.ShouldBeGreaterThan(100);
        var found = files.SelectMany(file => Found(file, File.ReadAllText(Path.Combine(RepositoryFiles.Root, file)))).ToList();
        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    // The samples split the upper-case word: NoHandWrittenSqlTests reads this file too and would take them for SQL.
    [Theory]
    [InlineData("var x = \"PRAG" + "MA journal_mode=WAL;\";")]
    [InlineData("var x = \"pragma synchronous = NORMAL\";")]
    [InlineData("var x = $\"PRAG" + "MA {name}\";")]
    [InlineData("var x = \"\"\"journal_mode\"\"\";")]
    [InlineData("var x = \"wal_checkpoint(TRUNCATE)\";")]
    [InlineData("var mode = SqliteJournalMode.Wal;")]
    public void ALineThatSetsTheJournalModeIsFound(string code) => Found("sample.cs", Wrap(code)).ShouldNotBeEmpty();

    [Theory]
    [InlineData("#pragma warning disable 219\nvar x = 1;")]
    [InlineData("// PRAG" + "MA journal_mode=WAL was not taken (0.1.80)\nvar x = 1;")]
    [InlineData("e.HasNoKey().ToView(\"pragma_secure_delete\");")]
    [InlineData("var x = \"Pragmatic choices\";")]
    public void APragmaReadOrACommentIsNotFound(string code) => Found("sample.cs", Wrap(code)).ShouldBeEmpty();

    private static string Wrap(string code) => "class C { void M() {\n" + code + "\n} }";

    private static IEnumerable<string> Found(string file, string text)
    {
        var root = CSharpSyntaxTree.ParseText(text).GetRoot();
        foreach (var token in root.DescendantTokens())
        {
            var hit = token.Kind() switch
            {
                SyntaxKind.StringLiteralToken or SyntaxKind.Utf8StringLiteralToken or SyntaxKind.InterpolatedStringTextToken
                    or SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken
                    or SyntaxKind.Utf8SingleLineRawStringLiteralToken or SyntaxKind.Utf8MultiLineRawStringLiteralToken => Forbidden().IsMatch(token.ValueText),
                SyntaxKind.IdentifierToken => token.ValueText.Contains("JournalMode", StringComparison.OrdinalIgnoreCase),
                _ => false,
            };
            if (hit)
            {
                yield return $"{file}:{token.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {token.Text}";
            }
        }
    }

    // A PRAGMA statement (the word, then a name), or a journal mode / WAL checkpoint named in a string.
    [GeneratedRegex(@"\bpragma\s+\w|\bpragma\s*$|journal_mode|wal_checkpoint|wal_autocheckpoint", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();
}
