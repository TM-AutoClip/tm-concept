using Shouldly;
using TMConcept.Core.Hardware;
using TMConcept.Desktop.Catalog;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// One read of this computer for every model picker (0.1.80, B6b): the concepts and the video pickers each looked again on a profile change.
/// Read again when the image acceleration setting changes or after an install (<see cref="IHardwareSnapshotProvider.Refresh"/>).
/// </summary>
public sealed class HardwareSnapshotProviderTests
{
    [Fact]
    public async Task PickersShareOneReadUntilTheSettingChangesOrAnInstallRefreshesIt()
    {
        var setting = new Setting();
        var provider = new CountingProvider(setting);

        var both = await Task.WhenAll(provider.GetAsync(), provider.GetAsync());
        await provider.GetAsync();
        provider.Reads.ShouldBe(1, "two pickers and a later load share one read");
        both[0].ShouldBeSameAs(both[1]);

        setting.Value = ImageAcceleration.Cpu;
        await provider.GetAsync();
        provider.Reads.ShouldBe(2, "another image acceleration setting chooses another build");

        provider.Refresh();
        await provider.GetAsync();
        provider.Reads.ShouldBe(3, "after an install the computer is read again");
    }

    [Fact]
    public void APageSeesOnlyThePartsItsStepsUse()
    {
        var cards = new GpuReport([], false, false);
        var all = new HardwareSnapshot(new ImageBackendChoice(ImageBackend.Cpu, ImageAcceleration.Automatic, null), cards, cards);

        var concepts = all.For(images: false, speech: false, appModels: true);
        concepts.Images.ShouldBeNull();
        concepts.SpeechCards.ShouldBeNull();
        concepts.AppCards.ShouldBeSameAs(cards);
        all.For(images: true, speech: true, appModels: false).ShouldBe(all with { AppCards = null });
    }

    private sealed class Setting : IImageAccelerationSetting
    {
        public ImageAcceleration Value { get; set; }
    }

    private sealed class CountingProvider(IImageAccelerationSetting setting) : HardwareSnapshotProviderBase(setting)
    {
        private int _reads;

        public int Reads => Volatile.Read(ref _reads);

        protected override HardwareSnapshot Read()
        {
            Interlocked.Increment(ref _reads);
            return new HardwareSnapshot();
        }
    }
}
