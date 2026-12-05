using Shouldly;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Storage.Stores;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Core;

/// <summary>
/// Plan 0.1.92 review: <see cref="IStepModelCopy.CopyOf"/> is the one place that copies a step model choice (the copy into the other
/// direction and the step picker's clone use it), so every field of the choice is carried and only the profile and the direction change.
/// </summary>
public sealed class StepModelChoiceCopyTests
{
    [Fact]
    public async Task ACopyCarriesEveryFieldAndOnlyItsScopeChanges()
    {
        using var h = await StorageHarness.CreatedAsync();
        var copies = new StepModelCopy(new StepModelStore(h.Database), Styled.Frames, new Documents.RecordingLogger<StepModelCopy>());
        var choice = new StepModelChoice
        {
            Step = "voice",
            ProfileId = Guid.NewGuid(),
            Format = VideoFormat.Vertical,
            Provider = "openai",
            Model = "tts-1",
            KeyId = Guid.NewGuid(),
            OptionsJson = "{\"voice\":\"alloy\"}",
        };
        var profileId = Guid.NewGuid();

        var copy = copies.CopyOf(choice, profileId, VideoFormat.Horizontal);

        copy.ShouldNotBeSameAs(choice);
        copy.ProfileId.ShouldBe(profileId);
        copy.Format.ShouldBe(VideoFormat.Horizontal);
        foreach (var property in typeof(StepModelChoice).GetProperties()
            .Where(p => p.Name is not nameof(StepModelChoice.ProfileId) and not nameof(StepModelChoice.Format)))
        {
            property.GetValue(copy).ShouldBe(property.GetValue(choice), property.Name);
        }
    }
}
