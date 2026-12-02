using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Logging;

/// <summary>
/// A logger the app's own logger providers hand out (code layout 4, 0.1.87): the daily log file's (<see cref="IFileLoggerProvider"/>) and the
/// activity panel's (<see cref="IActivityLoggerProvider"/>). The rest of the app writes through <see cref="ILogger"/> as always.
/// </summary>
public interface IAppLogger : ILogger
{
}
