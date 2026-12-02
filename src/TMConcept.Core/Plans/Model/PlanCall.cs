namespace TMConcept.Core.Plans;

/// <summary>
/// What every plan call of one video shares (release 4: a long video makes one call per part, <see cref="PlanParts"/>): the chat client and
/// its model, the request, the progress that counts the costs, the system text's context and the system text itself (the same for every part,
/// so the cache is read).
/// </summary>
public sealed record PlanCall(Chat.IChatClient Chat, Models.ResolvedModel Model, PlanRequest Request, Videos.IVideoStepProgress Steps,
    PlanPromptContext Context, string System) : IPlanCall;
