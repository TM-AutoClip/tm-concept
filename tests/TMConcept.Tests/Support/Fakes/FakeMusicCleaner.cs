using TMConcept.Core.Music;
using TMConcept.Tests.Desktop;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// A sound cleaner that needs <paramref name="component"/> and writes a small file as its cleaned copy (music 5). It implements the contract
/// itself, with a name key that is not <c>music.cleaner.&lt;key&gt;</c> (review of music 5): a screen that built the key from the stored
/// cleaner key instead of reading the cleaner's own would show the wrong text.
/// </summary>
internal sealed class FakeMusicCleaner(FakeComponent component) : IMusicCleaner
{
    /// <summary>How many times it cleaned.</summary>
    public int Calls { get; private set; }

    /// <summary>Read while it cleans (the cleaning flow's active folders).</summary>
    public Func<IReadOnlyCollection<string>>? Active { get; set; }

    /// <summary>What <see cref="Active"/> gave during the last run.</summary>
    public IReadOnlyCollection<string> ActiveDuringRun { get; private set; } = [];

    /// <summary>The work folder of the last run.</summary>
    public string Work { get; private set; } = string.Empty;

    /// <inheritdoc />
    public string Key => "fake";

    /// <inheritdoc />
    public string NameKey => "tests.fake-cleaner.name";

    /// <inheritdoc />
    public IReadOnlyList<string> Components { get; } = [component.Code];

    /// <inheritdoc />
    public bool Ready => component.Ready;

    /// <inheritdoc />
    public async Task CleanAsync(string input, string output, string work, CancellationToken cancellationToken)
    {
        Calls++;
        Work = work;
        ActiveDuringRun = Active?.Invoke() ?? [];
        Directory.CreateDirectory(work);
        await File.WriteAllBytesAsync(output, [0x66, 0x4C, 0x61, 0x43], cancellationToken);
    }
}
