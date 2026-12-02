namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="ModelLook"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IModelLook
{
    /// <summary>See <see cref="ModelLook.Note"/>.</summary>
    string Note { get; }

    /// <summary>See <see cref="ModelLook.IsOk"/>.</summary>
    bool IsOk { get; }

    /// <summary>See <see cref="ModelLook.IsWarning"/>.</summary>
    bool IsWarning { get; }

    /// <summary>See <see cref="ModelLook.IsCaution"/>.</summary>
    bool IsCaution { get; }

    /// <summary>See <see cref="ModelLook.IsError"/>.</summary>
    bool IsError { get; }

    /// <summary>See <see cref="ModelLook.Fit"/>.</summary>
    ModelFitResult Fit { get; }
}
