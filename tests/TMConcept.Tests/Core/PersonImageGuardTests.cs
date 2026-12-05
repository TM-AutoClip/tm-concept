using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;
using TMConcept.Core.Security;
using TMConcept.Tests.Providers;

namespace TMConcept.Tests.Core;

/// <summary>
/// Plan 0.1.95: a person photo (<see cref="ImageRole.Person"/>) never goes to a free-tier model by default; for a free model whose terms
/// allow asking the user may send it anyway for one call; under NVIDIA's trial terms never, not even when asked. Nothing is sent when the
/// guard refuses; other images and paid models pass untouched.
/// </summary>
public sealed class PersonImageGuardTests
{
    private static readonly ChatResponse Ok = new("ok", new ChatUsage(10, 0, 0, 5), null, "end_turn", "req-1");

    private static readonly ImagePart Face = new([1, 2, 3], "image/png", ImageRole.Person);

    [Fact]
    public async Task AFaceImageIsBlockedForAFreeTierModelUntilTheUserSendsItAnywayForThatCall()
    {
        var fake = new FakeChat().Answer(_ => Ok);
        var guard = Guard(fake);
        var model = Model(freeTier: true, terms: string.Empty);
        guard.RuleFor(model).ShouldBe(PersonImageRule.AskEachTime);

        var refused = await Should.ThrowAsync<PersonImageBlockedException>(() =>
            guard.Create(model, "key").SendAsync(new ChatRequest("s", "u", Images: [Face]), CancellationToken.None));
        refused.CanSendAnyway.ShouldBeTrue();
        refused.Provider.ShouldBe("openrouter");
        fake.Requests.ShouldBeEmpty("nothing is sent or paid when the guard refuses");

        // The user's "send anyway" holds for that one call only.
        (await guard.Create(model, "key").SendAsync(new ChatRequest("s", "u", Images: [Face], SendPersonImagesAnyway: true), CancellationToken.None))
            .Text.ShouldBe("ok");
        fake.Requests.ShouldHaveSingleItem();
        await Should.ThrowAsync<PersonImageBlockedException>(() =>
            guard.Create(model, "key").SendAsync(new ChatRequest("s", "u", Images: [Face]), CancellationToken.None));
        fake.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task NvidiasTrialTermsNeverTakeAFaceImageNotEvenWhenTheUserSaysSendAnyway()
    {
        var fake = new FakeChat();
        var guard = Guard(fake);
        var model = Model(freeTier: true, terms: NvidiaTrialModelTerms.TermsCode);
        guard.RuleFor(model).ShouldBe(PersonImageRule.Never);

        var refused = await Should.ThrowAsync<PersonImageBlockedException>(() =>
            guard.Create(model, "key").SendAsync(new ChatRequest("s", "u", Images: [Face], SendPersonImagesAnyway: true), CancellationToken.None));
        refused.CanSendAnyway.ShouldBeFalse("no 'send anyway' under these terms");
        fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task OtherImagesAndPaidModelsPassUntouched()
    {
        var fake = new FakeChat().Answer(_ => Ok).Answer(_ => Ok).Answer(_ => Ok);
        var guard = Guard(fake);
        var free = Model(freeTier: true, terms: string.Empty);
        var paid = Model(freeTier: false, terms: string.Empty);

        await guard.Create(free, "key").SendAsync(new ChatRequest("s", "u", Images: [new ImagePart([1], "image/png", ImageRole.Page),
            new ImagePart([2], "image/png", ImageRole.Content)]), CancellationToken.None);
        await guard.Create(free, "key").SendAsync(new ChatRequest("s", "u"), CancellationToken.None);
        guard.RuleFor(paid).ShouldBe(PersonImageRule.Send);
        await guard.Create(paid, "key").SendAsync(new ChatRequest("s", "u", Images: [Face]), CancellationToken.None);

        fake.Requests.Count.ShouldBe(3);
        fake.Requests[2].Images!.ShouldHaveSingleItem().Role.ShouldBe(ImageRole.Person);
    }

    [Fact]
    public void TwoTermsClassesWithOneCodeAreAWiringError() =>
        Should.Throw<InvalidOperationException>(() => new ModelTermsCatalog([new NvidiaTrialModelTerms(), new NvidiaTrialModelTerms()]));

    private static PersonImageGuard Guard(FakeChat inner) =>
        new(inner, new ModelTermsCatalog([new NvidiaTrialModelTerms()]), NullLogger<PersonImageGuard>.Instance);

    private static CatalogModel Model(bool freeTier, string terms) => new()
    {
        Provider = "openrouter", Id = "vision-test", Name = "Vision test", Capabilities = ModelCapability.Chat | ModelCapability.Vision,
        FreeTier = freeTier, Terms = terms,
    };
}
