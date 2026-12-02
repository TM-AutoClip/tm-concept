namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanCall"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanCall
{
    /// <summary>See <see cref="PlanCall.Chat"/>.</summary>
    Chat.IChatClient Chat { get; }

    /// <summary>See <see cref="PlanCall.Model"/>.</summary>
    Models.ResolvedModel Model { get; }

    /// <summary>See <see cref="PlanCall.Request"/>.</summary>
    PlanRequest Request { get; }

    /// <summary>See <see cref="PlanCall.Steps"/>.</summary>
    Videos.IVideoStepProgress Steps { get; }

    /// <summary>See <see cref="PlanCall.Context"/>.</summary>
    PlanPromptContext Context { get; }

    /// <summary>See <see cref="PlanCall.System"/>.</summary>
    string System { get; }
}
