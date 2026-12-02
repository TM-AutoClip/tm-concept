namespace TMConcept.Engines.Tools;

/// <summary>How often and how patiently a download is tried again.</summary>
public interface IDownloadPolicy
{
    /// <summary>The tries in all.</summary>
    int Attempts { get; }

    /// <summary>The wait after the first failure.</summary>
    TimeSpan FirstDelay { get; }

    /// <summary>The longest wait.</summary>
    TimeSpan MaxDelay { get; }

    /// <summary>How long a read may stall.</summary>
    TimeSpan ReadTimeout { get; }

    /// <summary>The wait after the given failed try.</summary>
    TimeSpan DelayAfter(int attempt);
}
