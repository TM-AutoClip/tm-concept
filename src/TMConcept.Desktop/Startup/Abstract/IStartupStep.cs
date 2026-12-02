namespace TMConcept.Desktop.Startup;

/// <summary>The read side of <see cref="StartupStep"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IStartupStep
{
    /// <summary>See <see cref="StartupStep.Stage"/>.</summary>
    StartupStage Stage { get; }

    /// <summary>See <see cref="StartupStep.Run"/>.</summary>
    Func<IProgress<StartupStage>, Task> Run { get; }

    /// <summary>See <see cref="StartupStep.Handle"/>.</summary>
    Func<Exception, bool>? Handle { get; }
}
