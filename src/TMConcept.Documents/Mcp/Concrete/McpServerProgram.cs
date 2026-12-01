using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace TMConcept.Documents.Mcp;

/// <summary>
/// A started MCP server program (<see cref="McpStdioChannel.Start"/>): ending it kills it with its child processes and waits at most
/// <see cref="McpStdioChannel.ExitWaitMax"/> for that (a descendant that kept the error output open cannot hold the page busy), then stops
/// reading its error output; disposing it lets go of the process and of its adoption by the app's child process guard.
/// </summary>
public sealed class McpServerProgram(Process process, IDisposable adoption, ILogger logger) : McpServerProgramBase(logger)
{
    /// <inheritdoc />
    public override async Task EndAsync()
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                using var wait = new CancellationTokenSource(McpStdioChannel.ExitWaitMax);
                try
                {
                    await process.WaitForExitAsync(wait.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Something the program started still holds its error output: the app goes on (the guard ends it with the app).
                    Logger.LogWarning("An MCP server program did not end within {Seconds} s", McpStdioChannel.ExitWaitMax.TotalSeconds);
                }
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            Logger.LogWarning(ex, "An MCP server program could not be ended");
        }
        finally
        {
            try
            {
                process.CancelErrorRead();
            }
            catch (InvalidOperationException ex)
            {
                Logger.LogDebug(ex, "The MCP server's error output was not being read");
            }
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && !Disposed)
        {
            process.Dispose();
            adoption.Dispose();
        }

        base.Dispose(disposing);
    }
}
