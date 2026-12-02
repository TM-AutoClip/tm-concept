using Shouldly;
using TMConcept.Core.Duplicates;

namespace TMConcept.Tests.Core;

public sealed class DuplicateCheckTests
{
    private static DuplicateSubject S(int number, string title, string summary = "") => new(Guid.NewGuid(), number, title, summary);

    [Fact]
    public void SameTitleIsADuplicateEvenWithOtherCaseAndLetters()
    {
        var verdicts = new DuplicateCheck().Sift([S(0, "BİZANS'IN SURLARI")], [S(1, "Bizansın surları")]);
        verdicts.Single().Result.Kind.ShouldBe(DuplicateKind.Duplicate);
        verdicts.Single().Result.OtherNumber.ShouldBe(1);
    }

    [Fact]
    public void DifferentPartOfASeriesIsAContinuation()
    {
        var result = new DuplicateCheck().Sift([S(0, "Nika Riot — Part 3")], [S(1, "Nika Riot — Part 2")]).Single().Result;
        result.Kind.ShouldBe(DuplicateKind.Continuation);
        result.Accepted.ShouldBeTrue();
    }

    [Fact]
    public void SamePartIsADuplicate() =>
        new DuplicateCheck().Sift([S(0, "Nika İsyanı 2. bölüm")], [S(1, "Nika İsyanı — Bölüm 2")]).Single().Result.Kind.ShouldBe(DuplicateKind.Duplicate);

    [Fact]
    public void UnrelatedTitleIsNew() =>
        new DuplicateCheck().Sift([S(0, "Roman concrete under the sea")], [S(1, "Greek fire formula")]).Single().Result.Kind.ShouldBe(DuplicateKind.New);

    [Fact]
    public void SecondCopyInTheSameBatchIsDropped()
    {
        var verdicts = new DuplicateCheck().Sift([S(0, "The water clock of Ctesibius"), S(0, "The Water Clock of Ctesibius!")], []);
        verdicts[0].Result.Accepted.ShouldBeTrue();
        verdicts[1].Result.Kind.ShouldBe(DuplicateKind.Duplicate);
    }

    [Fact]
    public void SplitPartReadsCommonMarkers()
    {
        new DuplicateCheck().SplitPart("Punic Wars – Part 4").ShouldBe(("Punic Wars", 4));
        new DuplicateCheck().SplitPart("Lale Devri (5. kısım)").ShouldBe(("Lale Devri", 5));
        new DuplicateCheck().SplitPart("No marker").ShouldBe(("No marker", 0));
    }

    [Fact]
    public void CodeIsLanguageNeutral()
    {
        var result = new DuplicateResult(DuplicateKind.Similar, 0.714, Guid.Empty, 212, "x");
        result.Code.ShouldBe("similar:212:0.71");
    }

    [Fact]
    public void ADuplicateOfAMadeVideoIsThrownAwayEvenWhenARetryableConceptOfTheSameTitleMatchesFirst()
    {
        // Release 3 review: the soft (retryable) match came first at the same score and hid the hard one (the made video).
        var retryable = S(1, "Greek fire: the secret weapon");
        var produced = S(2, "Greek fire: the secret weapon");
        var soft = new Func<Guid, Guid, bool>((_, other) => other == retryable.Id);

        var result = new DuplicateCheck().Sift([S(0, "Greek Fire: The Secret Weapon")], [retryable, produced], "en", soft).Single().Result;

        result.Kind.ShouldBe(DuplicateKind.Duplicate, "the made video's duplicate still throws the concept away");
        result.OtherId.ShouldBe(produced.Id);
        new DuplicateCheck().Sift([S(0, "Greek Fire: The Secret Weapon")], [retryable], "en", soft).Single().Result.Kind
            .ShouldBe(DuplicateKind.Similar, "only a retryable concept near it: kept with a badge");
    }

    [Fact]
    public void TheMeaningCheckWeighsMadeAndRetryableConceptsApartToo()
    {
        var retryable = S(1, "Greek fire");
        var produced = S(2, "Greek fire again");
        var vector = new float[] { 1, 0, 0 };

        var result = new SemanticCheck().Check(vector, [(retryable, new float[] { 1, 0, 0 }), (produced, new float[] { 0.95f, 0.05f, 0 })], id => id == retryable.Id);

        result.Kind.ShouldBe(DuplicateKind.Duplicate, "the closer retryable concept does not hide the made one");
        result.OtherId.ShouldBe(produced.Id);
        new SemanticCheck().Check(vector, [(retryable, new float[] { 1, 0, 0 })], id => id == retryable.Id).Kind.ShouldBe(DuplicateKind.Similar);
    }
}
