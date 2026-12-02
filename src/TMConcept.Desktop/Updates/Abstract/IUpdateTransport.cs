namespace TMConcept.Desktop.Updates;

/// <summary>The read side of <see cref="UpdateTransport"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IUpdateTransport
{
    /// <summary>See <see cref="UpdateTransport.CreateHandler"/>.</summary>
    Func<HttpMessageHandler> CreateHandler { get; }
}
