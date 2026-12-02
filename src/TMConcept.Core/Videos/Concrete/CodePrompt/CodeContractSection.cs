namespace TMConcept.Core.Videos;

/// <summary>
/// The engine's contract for the code mode of this model (<see cref="Engines.IVideoEngine.ContractOf"/>; 1 Dec 2026: the mode is the one the
/// guide was chosen for, so the two never disagree).
/// </summary>
public sealed class CodeContractSection : VideoCodePromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 20;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => context.Engine.ContractOf(context.Mode);
}
