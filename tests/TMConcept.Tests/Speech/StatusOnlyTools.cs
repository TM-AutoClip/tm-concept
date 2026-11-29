using TMConcept.Core.Tools;

namespace TMConcept.Tests.Speech;

/// <summary>A tool locator of the tests that only answers <see cref="Status"/> (the parts under test read nothing else).</summary>
internal abstract class StatusOnlyTools : IToolLocator
{
    public abstract ToolStatus Status(ToolKind tool);

    public string Require(ToolKind tool) => Status(tool) is { Ready: true } status
        ? status.ExecutablePath
        : throw new ToolInstallException(tool + " is not installed.") { Code = "missing" };

    public string Sibling(ToolKind tool, string name) => Path.Combine(Path.GetDirectoryName(Require(tool))!, name);

    public string InstallFolder(ToolKind tool) => throw new NotSupportedException();
}
