using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>The closing request of the user text.</summary>
public sealed class CodeUserEndSection : VideoCodeUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 100;

    /// <inheritdoc />
    protected override string Write(RenderInput input, string frame) => "Write the file now.";
}
