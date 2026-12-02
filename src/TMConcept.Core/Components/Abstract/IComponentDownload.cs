namespace TMConcept.Core.Components;

/// <summary>The read side of <see cref="ComponentDownload"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IComponentDownload
{
    /// <summary>See <see cref="ComponentDownload.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="ComponentDownload.Host"/>.</summary>
    string Host { get; }

    /// <summary>See <see cref="ComponentDownload.ApproximateBytes"/>.</summary>
    long ApproximateBytes { get; }
}
