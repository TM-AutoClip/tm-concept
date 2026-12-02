using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="StepOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IStepOption
{
    /// <summary>See <see cref="StepOption.Kind"/>.</summary>
    StepOptionKind Kind { get; }

    /// <summary>See <see cref="StepOption.Model"/>.</summary>
    CatalogModel? Model { get; }

    /// <summary>See <see cref="StepOption.Label"/>.</summary>
    string Label { get; }

    /// <summary>See <see cref="StepOption.Kept"/>.</summary>
    StepModelChoice? Kept { get; }

    /// <summary>See <see cref="StepOption.IsOk"/>.</summary>
    bool IsOk { get; }

    /// <summary>See <see cref="StepOption.IsWarning"/>.</summary>
    bool IsWarning { get; }

    /// <summary>See <see cref="StepOption.IsCaution"/>.</summary>
    bool IsCaution { get; }

    /// <summary>See <see cref="StepOption.IsError"/>.</summary>
    bool IsError { get; }

    /// <summary>See <see cref="StepOption.Notes"/>.</summary>
    string Notes { get; }

    /// <summary>See <see cref="StepOption.HasNotes"/>.</summary>
    bool HasNotes { get; }
}
