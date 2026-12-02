namespace TMConcept.Core.Diagnostics;

/// <summary>
/// The base of the app's own exceptions that derive from <see cref="Exception"/> directly (0.1.83, code layout): one place for the standard
/// constructors and the <see cref="IAppError"/> contract. A <c>catch (Exception)</c> still catches every one, as before.
/// </summary>
public abstract class ConceptException : Exception, IAppError
{
    /// <summary>Without a message.</summary>
    protected ConceptException()
    {
    }

    /// <summary>With a message.</summary>
    protected ConceptException(string message)
        : base(message)
    {
    }

    /// <summary>With a message and the error that caused it.</summary>
    protected ConceptException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
