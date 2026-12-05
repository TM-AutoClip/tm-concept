using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;

namespace TMConcept.Core.Chat;

/// <summary>
/// Every chat call of the app, watched for the provider's "not found for account" (plan 0.1.95): the model is marked as out of reach for the
/// saved key the call used (<see cref="IModelAccessStore"/>; the pickers grey it, the resolver does not start a step with it) and the error goes
/// on to the caller unchanged, also when the mark cannot be written (logged). Chat calls only: an image, speech, music or embedding engine that
/// answers "not found for account" shows the provider's <c>no_access</c> error but marks nothing (a known limit of plan 0.1.95; NVIDIA's
/// provider of plan 0.1.96 is chat only, so its models are marked here; a point that sees every provider call is still open).
/// </summary>
public sealed class AccessMarkingChatClientFactory(IChatClientFactory inner, IModelAccessStore access, ILogger<AccessMarkingChatClientFactory> logger)
    : IChatClientFactory
{
    /// <inheritdoc />
    public IChatClient Create(CatalogModel model, string apiKey) => new Client(inner.Create(model, apiKey), apiKey, access, logger);

    private sealed class Client(IChatClient inner, string apiKey, IModelAccessStore access, ILogger logger) : IChatClient
    {
        public CatalogModel Model => inner.Model;

        public async Task<ChatResponse> SendAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            try
            {
                return await inner.SendAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (ProviderException ex) when (ex.IsNoAccess)
            {
                await MarkAsync().ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>Writes the mark; a mark that cannot be written (the database busy, the vault closed) is logged, never put in place of the provider's error.</summary>
        private async Task MarkAsync()
        {
            try
            {
                await access.MarkAsync(inner.Model, apiKey, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(LogEvents.OnScreen, ex, "{Provider} cannot reach {Model} with this key, but the mark could not be written; the provider's error is shown",
                    inner.Model.Provider, inner.Model.Id);
            }
        }
    }
}
