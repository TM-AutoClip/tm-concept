using System.Text.RegularExpressions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;
using TMConcept.Core.Security;
using TMConcept.Providers.Catalog;
using TMConcept.Tests.Desktop;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// Plan 0.1.95: every image the app sends to a chat model goes through the person image guard. Every <see cref="ImagePart"/> names its role
/// where it is made (the record has no default role), the app's chat factory is the guard, and nothing in the app reaches the raw factory
/// or a provider's chat transport around it (only the composition root wires them, inside the guard).
/// </summary>
public sealed class PersonImageGuardArchitectureTests
{
    private const string CompositionRoot = "src/TMConcept.Desktop/Composition/Concrete/ProviderModule.cs";

    [Fact]
    public void EveryImagePartNamesItsRole()
    {
        var constructor = typeof(ImagePart).GetConstructors().ShouldHaveSingleItem();
        constructor.GetParameters().Single(p => p.ParameterType == typeof(ImageRole)).HasDefaultValue.ShouldBeFalse();

        var made = 0;
        var found = new List<string>();
        foreach (var file in RepositoryFiles.Sources("*.cs").Where(f => f.StartsWith("src/", StringComparison.Ordinal)))
        {
            var text = File.ReadAllText(Path.Combine(RepositoryFiles.Root, file));
            foreach (var arguments in Arguments(text, "new ImagePart("))
            {
                made++;
                if (!arguments.Contains("ImageRole.", StringComparison.Ordinal))
                {
                    found.Add(file + ": new ImagePart(" + arguments + ")");
                }
            }
        }

        made.ShouldBeGreaterThanOrEqualTo(5, "the scene picture, the quality review frames and the document pages");
        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    /// <summary>The argument text of every call that starts with <paramref name="opening"/> (up to its matching parenthesis).</summary>
    private static IEnumerable<string> Arguments(string text, string opening)
    {
        for (var at = text.IndexOf(opening, StringComparison.Ordinal); at >= 0; at = text.IndexOf(opening, at + 1, StringComparison.Ordinal))
        {
            var start = at + opening.Length;
            var depth = 1;
            var end = start;
            while (end < text.Length && depth > 0)
            {
                depth += text[end] switch { '(' => 1, ')' => -1, _ => 0 };
                end++;
            }

            yield return text[start..(end - 1)];
        }
    }

    [Fact]
    public void NothingReachesTheRawChatFactoryOrAChatTransportAroundTheGuard()
    {
        var raw = new Regex(@"(?<![\w.])ChatClientFactory\b");
        var transport = new Regex(@"\bIChatTransport\b");
        var found = new List<string>();
        foreach (var file in RepositoryFiles.Sources("*.cs").Where(f => f.StartsWith("src/", StringComparison.Ordinal) && f != CompositionRoot))
        {
            var text = File.ReadAllText(Path.Combine(RepositoryFiles.Root, file));
            if (raw.IsMatch(text) && !file.EndsWith("/Chat/Concrete/ChatClientFactory.cs", StringComparison.Ordinal))
            {
                found.Add(file + ": the raw chat factory");
            }

            if (transport.IsMatch(text) && !file.StartsWith("src/TMConcept.Providers/", StringComparison.Ordinal))
            {
                found.Add(file + ": a chat transport");
            }
        }

        found.ShouldBeEmpty(string.Join(Environment.NewLine, found));
    }

    [Fact]
    public async Task TheAppsChatFactoryIsTheGuardAndRefusesBeforeAnythingIsSent()
    {
        using var h = new DesktopHarness();
        var chats = h.Get<IChatClientFactory>();
        chats.ShouldBeAssignableTo<IPersonImageGuard>();

        // A free-tier model of a real provider with a fake key: the guard refuses before the provider's transport is reached.
        var model = new CatalogModel { Provider = "openai", Id = "free-test", Name = "Free test", Capabilities = ModelCapability.Chat | ModelCapability.Vision, FreeTier = true };
        var request = new ChatRequest("s", "u", Images: [new ImagePart([1, 2, 3], "image/png", ImageRole.Person)]);
        var refused = await Should.ThrowAsync<PersonImageBlockedException>(() => chats.Create(model, "fake-test-key-0123456789").SendAsync(request, CancellationToken.None));
        refused.CanSendAnyway.ShouldBeTrue();
    }

    /// <summary>
    /// The terms code of every built-in catalog entry names a terms class of the app (review of plan 0.1.95): the repository catalog refuses an
    /// unknown code, and a typo here would otherwise give the model no terms, so the guard's "never, not even when the user asks" would fail open.
    /// </summary>
    [Fact]
    public void EveryTermsCodeOfTheBuiltInCatalogsIsAKnownTermsClass()
    {
        using var h = new DesktopHarness();
        var terms = h.Get<IModelTermsCatalog>();
        var unknown = h.Get<IEmbeddedModelCatalog>().FileModels.Where(m => m.Terms.Length > 0 && !terms.Knows(m.Terms))
            .Select(m => m.Provider + "/" + m.Id + ": " + m.Terms).ToList();

        unknown.ShouldBeEmpty(string.Join(Environment.NewLine, unknown));
        terms.Knows(NvidiaTrialModelTerms.TermsCode).ShouldBeTrue("the check reads the app's own terms classes");
    }
}
