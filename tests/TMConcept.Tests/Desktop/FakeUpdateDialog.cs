using TMConcept.Desktop.Dialogs;

namespace TMConcept.Tests.Desktop;

/// <summary>Answers the components question after a version change with <paramref name="choice"/> and records what it was shown.</summary>
internal sealed class FakeUpdateDialog(UpdateChoice choice) : IUpdateDialog
{
    public List<(string From, string To)> Asked { get; } = [];

    public List<string> Folders { get; } = [];

    public List<long> Sizes { get; } = [];

    public Task<UpdateChoice> AskAsync(string from, string to, string toolsFolder, long toolsBytes)
    {
        Asked.Add((from, to));
        Folders.Add(toolsFolder);
        Sizes.Add(toolsBytes);
        return Task.FromResult(choice);
    }
}
