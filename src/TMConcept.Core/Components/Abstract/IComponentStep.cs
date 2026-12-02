namespace TMConcept.Core.Components;

/// <summary>The read side of <see cref="ComponentStep"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IComponentStep
{
    /// <summary>See <see cref="ComponentStep.Index"/>.</summary>
    int Index { get; }

    /// <summary>See <see cref="ComponentStep.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="ComponentStep.State"/>.</summary>
    ComponentStepState State { get; }

    /// <summary>See <see cref="ComponentStep.Share"/>.</summary>
    double Share { get; }

    /// <summary>See <see cref="ComponentStep.Detail"/>.</summary>
    string Detail { get; }
}
