using Shouldly;
using TMConcept.Desktop.Composition;
using TMConcept.Desktop.Os;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// The container is validated with every operating system's services (0.1.78 review), not only the test machine's: the Linux key protector,
/// tool platform, sound output, child process guard and graphics card sources are registered only by <see cref="LinuxOsModule"/>, so a
/// required dependency added to one of them would otherwise reach a Linux user unchecked. Building validates every registration
/// (ValidateOnBuild) without resolving anything native.
/// </summary>
public sealed class EveryOsContainerTests
{
    public static TheoryData<string> Systems() => [.. new TMConcept.Desktop.Os.OsModules().All.Select(m => m.GetType().Name)];

    [Fact]
    public void EverySystemIsInTheList()
    {
        new TMConcept.Desktop.Os.OsModules().All.Select(m => m.GetType()).ShouldBe([typeof(WindowsOsModule), typeof(LinuxOsModule)], ignoreOrder: true);
    }

    [Theory]
    [MemberData(nameof(Systems))]
    public void TheContainerOfEverySystemValidates(string system)
    {
        var os = new TMConcept.Desktop.Os.OsModules().All.Single(m => m.GetType().Name == system);

        using var harness = new DesktopHarness(TestFolders.New("os-container-"), os, overrides: null);

        harness.Services.ShouldNotBeNull();
    }
}
