using TMConcept.Core.Components;

namespace TMConcept.Tests.Fakes;

/// <summary>The install record in memory: what is recorded is listed, a removal forgets it.</summary>
internal sealed class FakeInstallRecord : IInstallRecord
{
    private readonly List<InstalledComponent> _installed = [];

    public IReadOnlyList<InstalledComponent> List() => [.. _installed];

    public void Installed(string code, string? appVersion = null)
    {
        _installed.RemoveAll(c => c.Code == code);
        _installed.Add(new InstalledComponent { Code = code, AppVersion = appVersion ?? "test" });
    }

    public void Removed(string code) => _installed.RemoveAll(c => c.Code == code);
}
